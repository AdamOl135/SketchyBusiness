using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Networked sabotage. Clients ask to throw, swing the bat, drop it or pick something up; the host checks the
    /// rules (<see cref="SabotageReferee"/>), launches accepted throws to everyone as one message, simulates the flight
    /// itself to find what it hits, and announces the impact. Poop leaves a stink cloud wherever it lands. A swing is
    /// resolved on the spot (who is in reach) and announced once. Pickup slots, the stink clouds and the bat's holder are
    /// replicated, so late joiners see them. Every peer gets events for the visuals and HUD; nothing here touches
    /// avatars, cameras or UI directly.
    /// </summary>
    public sealed class SabotageController : NetworkBehaviour
    {
        private sealed class Flight
        {
            public ProjectileLaunch Launch;
            public float LastTime;
        }

        [SerializeField] private MatchController controller;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private SabotageConfig config;
        [Tooltip("The theater's answers to physical questions (host only).")]
        [SerializeField] private SabotageWorldBehaviour world;
        [Tooltip("Number of tomato prop variants (the first variants of the pickup props).")]
        [SerializeField] private int pickupVariants = 3;

        private NetworkList<PickupState> pickups;
        private NetworkList<CloudState> clouds;
        private NetworkList<CarryState> carries;
        private NetworkList<ulong> serumUsers;
        private NetworkList<NeckState> necks;
        private NetworkList<ConfusionState> confusions;
        private NetworkList<ShrinkState> shrinks;
        private NetworkList<ulong> chainsawHolders;
        private readonly NetworkVariable<ulong> batHolder = new();
        private NetworkSessionBehaviour session;

        // Host only.
        private readonly List<Flight> flights = new();
        private readonly HashSet<PlayerId> dirtyAmmo = new();
        private readonly HashSet<PlayerId> knownPlayers = new();
        private readonly List<PlayerId> dirtyScratch = new();
        private readonly List<Vector3> spotScratch = new();
        private readonly List<int> vanishedScratch = new();
        private PickupTrickle trickle;
        private readonly List<BatSwing.Candidate> candidateScratch = new();
        private readonly List<int> idScratch = new();
        private StinkCloudSet cloudSet;
        private SabotageReferee referee;
        private MatchStateMachine machine;
        private System.Random random;
        private double nextCloudPrune;
        private Vector3 pendingThrow = Vector3.forward;

        // Every peer.
        private ushort nextRequestId;

        /// <summary>A throw was launched (every peer, including the thrower).</summary>
        public event Action<ProjectileLaunch> Launched;
        /// <summary>A projectile landed (every peer).</summary>
        public event Action<ProjectileImpact> Impacted;
        /// <summary>The host refused one of this machine's sabotage requests (request id, reason, and item kind).</summary>
        public event Action<ushort, SabotageDenial, SabotageKind> ThrowDenied;
        /// <summary>A bat swing happened (every peer): the swing animation and sound, and the victim's fall.</summary>
        public event Action<BatSwingResult> BatSwung;
        public event Action LocalAmmoChanged;
        public event Action PickupsChanged;
        public event Action CloudsChanged;
        /// <summary>Someone picked up, dropped or lost the bat.</summary>
        public event Action BatHolderChanged;
        /// <summary>A needle injection happened (every peer): the jab animation and sound.</summary>
        public event Action<NeedleResult> NeedleUsed;
        /// <summary>A carried player was thrown (every peer; the held player's own machine launches them).</summary>
        public event Action<PlayerThrown> PlayerThrownEvent;
        /// <summary>Someone started or stopped carrying a player.</summary>
        public event Action CarriesChanged;
        /// <summary>Someone's serum started or wore off (big arms).</summary>
        public event Action SerumUsersChanged;
        /// <summary>A neck broke or healed (every peer; <see cref="NeckCount"/> / <see cref="GetNeck"/> have the list).</summary>
        public event Action NecksChanged;
        /// <summary>Someone's controls were reversed or came back to normal (every peer).</summary>
        public event Action ConfusionsChanged;
        /// <summary>A chainsaw chop happened (every peer): the swing animation, the sound and the sawdust.</summary>
        public event Action<ChainsawResult> ChainsawUsed;
        /// <summary>A player was shrunk or grew back (every peer; <see cref="ShrinkCount"/> / <see cref="GetShrink"/> have the list).</summary>
        public event Action ShrinksChanged;
        /// <summary>Someone picked up a chainsaw or used up its fuel (every peer).</summary>
        public event Action ChainsawHoldersChanged;

        public SabotageConfig Config => config;
        public SabotageAmmo LocalAmmo { get; private set; }
        public PlayerId LocalPlayerId => session != null ? session.LocalPlayerId : default;
        public bool Enabled => state.IsActive && state.Settings.Sabotage != SabotageMode.Off;
        /// <summary>Effect strength from the lobby setting (1 normal, lower for Low, 0 off).</summary>
        public float Intensity => state.IsActive ? config.IntensityFor(state.Settings.Sabotage) : 0f;
        public double ServerTime => IsSpawned ? NetworkManager.ServerTime.Time : 0d;
        public int PickupCount => pickups.Count;
        public PickupState GetPickup(int slot) => pickups[slot];
        public int CloudCount => clouds.Count;
        public CloudState GetCloud(int index) => clouds[index];

        /// <summary>Who holds the bat (invalid = it lies on the map or is gone for now).</summary>
        public PlayerId BatHolder => new(batHolder.Value);

        public bool LocalHoldsBat => BatHolder.IsValid && BatHolder == LocalPlayerId;

        /// <summary>The pickup slot that carries the bat (the last one).</summary>
        public int BatSlot => config.BatSlot;

        public int ConfusionCount => confusions.Count;
        public ConfusionState GetConfusion(int index) => confusions[index];

        /// <summary>When the player's controls are back to normal, in server time (0 = they are not reversed).</summary>
        public double ConfusedUntil(PlayerId player)
        {
            for (int i = 0; i < confusions.Count; i++)
            {
                if (confusions[i].PlayerValue == player.Value)
                    return confusions[i].EndTime;
            }
            return 0d;
        }

        public bool IsConfused(PlayerId player) => ConfusedUntil(player) > ServerTime;

        public int ShrinkCount => shrinks.Count;
        public ShrinkState GetShrink(int index) => shrinks[index];

        /// <summary>When the player grows back, in server time (0 = they are not shrunk).</summary>
        public double ShrunkUntil(PlayerId player)
        {
            for (int i = 0; i < shrinks.Count; i++)
            {
                if (shrinks[i].PlayerValue == player.Value)
                    return shrinks[i].EndTime;
            }
            return 0d;
        }

        public bool IsShrunk(PlayerId player) => ShrunkUntil(player) > ServerTime;

        /// <summary>When the player's cut legs regrow, in server time (0 = legs intact).</summary>
        public double LegsCutUntil(PlayerId player)
        {
            for (int i = 0; i < shrinks.Count; i++)
            {
                if (shrinks[i].PlayerValue == player.Value)
                    return shrinks[i].LegsCutEndTime;
            }
            return 0d;
        }

        public bool IsLegsCut(PlayerId player) => LegsCutUntil(player) > ServerTime;

        /// <summary>Whether <paramref name="player"/> holds a chainsaw (it is shown in their hand on every machine).</summary>
        public bool HasChainsaw(PlayerId player)
        {
            for (int i = 0; i < chainsawHolders.Count; i++)
            {
                if (chainsawHolders[i] == player.Value)
                    return true;
            }
            return false;
        }

        public int NeckCount => necks.Count;
        public NeckState GetNeck(int index) => necks[index];

        /// <summary>When the player's neck heals, in server time (0 = it is not broken).</summary>
        public double NeckBrokenUntil(PlayerId player)
        {
            for (int i = 0; i < necks.Count; i++)
            {
                if (necks[i].PlayerValue == player.Value)
                    return necks[i].EndTime;
            }
            return 0d;
        }

        public bool IsNeckBroken(PlayerId player) => NeckBrokenUntil(player) > ServerTime;

        public int CarryCount => carries.Count;
        public CarryState GetCarry(int index) => carries[index];

        /// <summary>Whether <paramref name="player"/> has drunk the serum (big arms).</summary>
        public bool HasSerum(PlayerId player)
        {
            for (int i = 0; i < serumUsers.Count; i++)
            {
                if (serumUsers[i] == player.Value)
                    return true;
            }
            return false;
        }

        /// <summary>The player holding <paramref name="target"/> overhead (invalid = nobody).</summary>
        public PlayerId CarrierOf(PlayerId target)
        {
            for (int i = 0; i < carries.Count; i++)
            {
                if (carries[i].TargetValue == target.Value)
                    return carries[i].Carrier;
            }
            return default;
        }

        /// <summary>The player <paramref name="carrier"/> holds overhead (invalid = nobody).</summary>
        public PlayerId CarriedBy(PlayerId carrier)
        {
            for (int i = 0; i < carries.Count; i++)
            {
                if (carries[i].CarrierValue == carrier.Value)
                    return carries[i].Target;
            }
            return default;
        }


        /// <summary>Host only: the referee (null until the match exists), for the missions.</summary>
        public SabotageReferee Referee => referee;

        /// <summary>Host only: the throw log (who threw at whom), for later features.</summary>
        public SabotageLog ServerLog => referee?.Log;

        private void Awake()
        {
            pickups = new NetworkList<PickupState>();
            clouds = new NetworkList<CloudState>();
            carries = new NetworkList<CarryState>();
            serumUsers = new NetworkList<ulong>();
            necks = new NetworkList<NeckState>();
            confusions = new NetworkList<ConfusionState>();
            shrinks = new NetworkList<ShrinkState>();
            chainsawHolders = new NetworkList<ulong>();
        }

        public override void OnNetworkSpawn()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            pickups.OnListChanged += HandlePickupsChanged;
            clouds.OnListChanged += HandleCloudsChanged;
            carries.OnListChanged += HandleCarriesChanged;
            serumUsers.OnListChanged += HandleSerumUsersChanged;
            necks.OnListChanged += HandleNecksListChanged;
            confusions.OnListChanged += HandleConfusionsListChanged;
            shrinks.OnListChanged += HandleShrinksListChanged;
            chainsawHolders.OnListChanged += HandleChainsawHoldersChanged;
            batHolder.OnValueChanged += HandleBatHolderChanged;
            if (IsServer)
            {
                necks.Clear();
                confusions.Clear();
                shrinks.Clear();
                chainsawHolders.Clear();
                pickups.Clear();
                clouds.Clear();
                carries.Clear();
                serumUsers.Clear();
                batHolder.Value = 0;
            }
            PickupsChanged?.Invoke();
            CloudsChanged?.Invoke();
            BatHolderChanged?.Invoke();
            CarriesChanged?.Invoke();
            SerumUsersChanged?.Invoke();
            NecksChanged?.Invoke();
            ConfusionsChanged?.Invoke();
            ShrinksChanged?.Invoke();
            ChainsawHoldersChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            pickups.OnListChanged -= HandlePickupsChanged;
            clouds.OnListChanged -= HandleCloudsChanged;
            carries.OnListChanged -= HandleCarriesChanged;
            serumUsers.OnListChanged -= HandleSerumUsersChanged;
            necks.OnListChanged -= HandleNecksListChanged;
            confusions.OnListChanged -= HandleConfusionsListChanged;
            shrinks.OnListChanged -= HandleShrinksListChanged;
            chainsawHolders.OnListChanged -= HandleChainsawHoldersChanged;
            batHolder.OnValueChanged -= HandleBatHolderChanged;
            if (machine != null)
            {
                machine.PhaseChanged -= HandlePhaseChanged;
                machine.RosterChanged -= HandleRosterChanged;
                machine.SettingsChanged -= RefreshPickupAvailability;
                machine.PlayerGuessed -= HandlePlayerGuessed;
            }
            if (referee != null)
            {
                referee.AmmoChanged -= MarkDirty;
                referee.BatChanged -= HandleBatChanged;
                referee.BatLost -= HandleBatLost;
                referee.CarryChanged -= HandleCarryChanged;
                referee.NeckChanged -= HandleNeckChanged;
                referee.ConfusionChanged -= HandleConfusionChanged;
                referee.ShrinkChanged -= HandleShrinkChanged;
            }
            referee = null;
            machine = null;
            knownPlayers.Clear();
            flights.Clear();
        }

        // ---------- Requests (any peer) ----------

        /// <summary>
        /// Asks the host to throw from <paramref name="origin"/> at <paramref name="aimPoint"/>. Returns false (and sends
        /// nothing) when this machine already knows it would be refused. <paramref name="requestId"/> tags the request.
        /// </summary>
        public bool RequestThrow(SabotageKind kind, Vector3 origin, Vector3 aimPoint, out ushort requestId)
        {
            requestId = 0;
            if (!IsSpawned || !Enabled || kind == SabotageKind.Bat || kind == SabotageKind.Needle || kind == SabotageKind.Serum || kind == SabotageKind.Chainsaw || ServerTime < LocalAmmo.CooldownEndsAt)
                return false;
            if (!HasAmmoFor(kind))
                return false;

            requestId = ++nextRequestId;
            ThrowRpc(kind, origin, aimPoint, requestId);
            return true;
        }

        /// <summary>Whether this machine's last ammo update says it can throw <paramref name="kind"/> at all.</summary>
        public bool HasAmmoFor(SabotageKind kind) => kind switch
        {
            SabotageKind.ShakeBomb => LocalAmmo.TotalBombs > 0,
            SabotageKind.Poop => LocalAmmo.TotalPoop > 0,
            SabotageKind.Bat => LocalAmmo.HasBat,
            SabotageKind.Needle => LocalAmmo.Needles > 0,
            SabotageKind.Serum => LocalAmmo.Serum > 0 && !LocalAmmo.SerumActive,
            SabotageKind.NeckBomb => LocalAmmo.NeckBombs > 0,
            SabotageKind.Potion => LocalAmmo.Potions > 0,
            SabotageKind.Chainsaw => LocalAmmo.HasChainsaw,
            _ => LocalAmmo.TotalTomatoes > 0
        };

        /// <summary>Chops with the chainsaw towards <paramref name="forward"/>. False (nothing sent) if we know we can't.</summary>
        public bool RequestChop(Vector3 forward)
        {
            if (!IsSpawned || !Enabled || !LocalAmmo.HasChainsaw || ServerTime < LocalAmmo.CooldownEndsAt)
                return false;

            ChopRpc(forward);
            return true;
        }

        /// <summary>Swings the bat towards <paramref name="forward"/>. False (nothing sent) if we know we can't.</summary>
        public bool RequestSwing(Vector3 forward)
        {
            if (!IsSpawned || !Enabled || !LocalAmmo.HasBat || ServerTime < LocalAmmo.BatCooldownEndsAt)
                return false;

            SwingRpc(forward);
            return true;
        }

        /// <summary>Jabs the needle towards <paramref name="forward"/>. False (nothing sent) if we know we can't.</summary>
        public bool RequestInject(Vector3 forward)
        {
            if (!IsSpawned || !Enabled || LocalAmmo.Needles <= 0 || ServerTime < LocalAmmo.CooldownEndsAt)
                return false;

            InjectRpc(forward);
            return true;
        }

        /// <summary>Drinks the serum (on yourself).</summary>
        public bool RequestUseSerum()
        {
            if (!IsSpawned || !Enabled || LocalAmmo.Serum <= 0 || LocalAmmo.SerumActive)
                return false;

            UseSerumRpc();
            return true;
        }

        /// <summary>With the serum active, lifts the nearest player in reach.</summary>
        public bool RequestGrab()
        {
            if (!IsSpawned || !Enabled || !LocalAmmo.SerumActive || LocalAmmo.Carrying)
                return false;

            GrabRpc();
            return true;
        }

        /// <summary>Throws the player we are carrying towards <paramref name="forward"/>.</summary>
        public bool RequestThrowCarried(Vector3 forward)
        {
            if (!IsSpawned || !LocalAmmo.Carrying)
                return false;

            ThrowCarriedRpc(forward);
            return true;
        }

        public void RequestPutDown()
        {
            if (IsSpawned && LocalAmmo.Carrying)
                PutDownRpc();
        }

        /// <summary>Puts away what is in hand (the bat is set down, anything else is discarded).</summary>
        public void RequestDrop()
        {
            if (IsSpawned && LocalAmmo.HeldKind.HasValue)
                DropRpc();
        }

        public void RequestPickUp(int slot)
        {
            if (IsSpawned && slot >= 0 && slot < pickups.Count)
                PickUpRpc((byte)slot);
        }

        private const float MaxVerticalReach = 2.25f;

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        private static Vector3 SanitizeForward(Vector3 forward)
        {
            if (!IsFinite(forward))
                return Vector3.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(SabotageKind kind, Vector3 origin, Vector3 aimPoint, ushort requestId, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId thrower))
                return;
            if (!world.TryGetPlayerPosition(thrower, out Vector3 avatarPosition))
            {
                DeniedRpc(requestId, SabotageDenial.Disabled, kind, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            double now = ServerTime;
            SabotageDenial denial = referee.TryThrow(thrower, kind, now, out int throwId);
            if (denial != SabotageDenial.None)
            {
                DeniedRpc(requestId, denial, kind, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            // Trust the client's hand position only near its avatar (as the host sees it), and cap the range.
            Vector3 chest = avatarPosition + Vector3.up;
            if (!IsFinite(origin) || (origin - chest).sqrMagnitude > config.OriginTolerance * config.OriginTolerance)
                origin = chest;
            if (!IsFinite(aimPoint))
                aimPoint = origin + Vector3.forward * 5f;
            Vector3 toAim = aimPoint - origin;
            if (toAim.sqrMagnitude > config.MaxRange * config.MaxRange)
                aimPoint = origin + toAim.normalized * config.MaxRange;

            Vector3 velocity = ThrowArc.Solve(origin, aimPoint, config.Gravity, config.ThrowSpeed, config.MinFlightSeconds,
                config.MaxFlightSeconds, out _);
            var launch = new ProjectileLaunch
            {
                Id = (ushort)throwId,
                RequestId = requestId,
                ThrowerValue = thrower.Value,
                Kind = kind,
                Origin = origin,
                Velocity = velocity,
                LaunchTime = now
            };
            flights.Add(new Flight { Launch = launch, LastTime = 0f });
            LaunchRpc(launch);
        }

        [Rpc(SendTo.Server)]
        private void SwingRpc(Vector3 forward, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId swinger) || !world.TryGetPlayerPosition(swinger, out Vector3 position))
                return;

            double now = ServerTime;
            SabotageDenial denial = referee.TrySwing(swinger, now, out int swingId);
            if (denial != SabotageDenial.None)
            {
                DeniedRpc(0, denial, SabotageKind.Bat, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            forward = SanitizeForward(forward);

            // Who is in reach: eligible players still guessing (not carried or immune), nearest in front of the swing.
            candidateScratch.Clear();
            foreach (PlayerId player in machine.Players)
            {
                if (player != swinger && machine.IsGuesser(player) && !referee.IsCarried(player) && !referee.Ledger.IsBatImmune(player, now)
                    && world.TryGetPlayerPosition(player, out Vector3 other))
                    candidateScratch.Add(new BatSwing.Candidate(player, other));
            }
            PlayerId target = default;
            BatSwing.TryPickTarget(position, forward, candidateScratch, config.BatReach + config.BatReachSlack, config.BatHalfAngleDegrees, out target, MaxVerticalReach);

            bool applied = referee.ResolveBatHit(swingId, target, now, out bool broke);
            Vector3 point = position + Vector3.up + forward;
            if (target.IsValid && world.TryGetPlayerPosition(target, out Vector3 victimPosition))
                point = victimPosition + Vector3.up;

            BatSwingRpc(new BatSwingResult
            {
                Id = (ushort)swingId,
                SwingerValue = swinger.Value,
                TargetValue = applied ? target.Value : 0UL,
                Applied = applied,
                Broke = broke,
                Direction = BatSwing.KnockbackDirection(forward),
                KnockbackMeters = config.KnockbackMeters,
                KnockbackSeconds = config.KnockbackSeconds,
                TumbleSeconds = (float)referee.Ledger.Rules.TumbleSeconds,
                Point = point
            });
        }

        [Rpc(SendTo.Server)]
        private void InjectRpc(Vector3 forward, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId injector) || !world.TryGetPlayerPosition(injector, out Vector3 position))
                return;

            double now = ServerTime;
            SabotageDenial denial = referee.TryInject(injector, now, out int injectId);
            if (denial != SabotageDenial.None)
            {
                DeniedRpc(0, denial, SabotageKind.Needle, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            forward = SanitizeForward(forward);

            candidateScratch.Clear();
            foreach (PlayerId player in machine.Players)
            {
                if (player != injector && machine.IsGuesser(player) && referee.BlindEyeOf(player) == 0 && world.TryGetPlayerPosition(player, out Vector3 other))
                    candidateScratch.Add(new BatSwing.Candidate(player, other));
            }
            BatSwing.TryPickTarget(position, forward, candidateScratch, config.NeedleReach + config.BatReachSlack, config.NeedleHalfAngleDegrees, out PlayerId target, MaxVerticalReach);

            bool applied = referee.ResolveInject(injectId, target, out byte eye);
            Vector3 point = position + Vector3.up + forward;
            if (target.IsValid && world.TryGetPlayerPosition(target, out Vector3 victimPosition))
                point = victimPosition + Vector3.up;

            NeedleRpc(new NeedleResult
            {
                Id = (ushort)injectId,
                InjectorValue = injector.Value,
                TargetValue = applied ? target.Value : 0UL,
                Applied = applied,
                Eye = eye,
                Point = point
            });
        }

        [Rpc(SendTo.Server)]
        private void ChopRpc(Vector3 forward, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId chopper) || !world.TryGetPlayerPosition(chopper, out Vector3 position))
                return;

            double now = ServerTime;
            SabotageDenial denial = referee.TryChop(chopper, now, out int chopId);
            if (denial != SabotageDenial.None)
            {
                DeniedRpc(0, denial, SabotageKind.Chainsaw, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            forward = SanitizeForward(forward);

            candidateScratch.Clear();
            foreach (PlayerId player in machine.Players)
            {
                if (player != chopper && machine.IsGuesser(player) && !referee.IsShrunk(player, now) && !referee.IsLegsCut(player, now)
                    && !referee.Ledger.IsShrinkImmune(player, now) && world.TryGetPlayerPosition(player, out Vector3 other))
                    candidateScratch.Add(new BatSwing.Candidate(player, other));
            }
            BatSwing.TryPickTarget(position, forward, candidateScratch, config.ChainsawReach + config.BatReachSlack, config.ChainsawHalfAngleDegrees, out PlayerId target, MaxVerticalReach);

            bool applied = referee.ResolveChop(chopId, target, now, out bool outOfFuel, out _);
            Vector3 point = position + Vector3.up + forward;
            if (target.IsValid && world.TryGetPlayerPosition(target, out Vector3 victimPosition))
                point = victimPosition + Vector3.up;

            ChainsawRpc(new ChainsawResult
            {
                Id = (ushort)chopId,
                ChopperValue = chopper.Value,
                TargetValue = applied ? target.Value : 0UL,
                Applied = applied,
                OutOfFuel = outOfFuel,
                Point = point
            });
        }

        [Rpc(SendTo.Server)]
        private void UseSerumRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId player))
                return;

            SabotageDenial denial = referee.TryUseSerum(player);
            if (denial != SabotageDenial.None)
                DeniedRpc(0, denial, SabotageKind.Serum, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        private void GrabRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId carrier) || !world.TryGetPlayerPosition(carrier, out Vector3 position))
                return;

            // The nearest uncarried player still guessing within reach (a little slack: the host sees others slightly behind).
            float reach = config.GrabReach + 0.75f;
            float best = reach * reach;
            PlayerId target = default;
            foreach (PlayerId player in machine.Players)
            {
                if (player == carrier || !machine.IsGuesser(player) || referee.IsCarried(player) || !world.TryGetPlayerPosition(player, out Vector3 other))
                    continue;
                Vector3 offset = other - position;
                if (Mathf.Abs(offset.y) > MaxVerticalReach)
                    continue;
                offset.y = 0f;
                if (offset.sqrMagnitude <= best)
                {
                    best = offset.sqrMagnitude;
                    target = player;
                }
            }

            if (!target.IsValid)
                return;

            SabotageDenial denial = referee.TryGrab(carrier, target);
            if (denial != SabotageDenial.None)
                DeniedRpc(0, denial, SabotageKind.Serum, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        private void ThrowCarriedRpc(Vector3 forward, RpcParams rpcParams = default)
        {
            if (referee == null || !TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId carrier) || !referee.IsCarrying(carrier))
                return;

            pendingThrow = SanitizeForward(forward);
            referee.Release(carrier, thrown: true, out _);
        }

        [Rpc(SendTo.Server)]
        private void PutDownRpc(RpcParams rpcParams = default)
        {
            if (referee != null && TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId carrier))
                referee.Release(carrier, thrown: false, out _);
        }

        [Rpc(SendTo.Server)]
        private void DropRpc(RpcParams rpcParams = default)
        {
            if (referee != null && TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId player))
                referee.TryDropHeld(player);
        }

        [Rpc(SendTo.Server)]
        private void PickUpRpc(byte slot, RpcParams rpcParams = default)
        {
            if (referee == null || slot >= pickups.Count || !TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId player))
                return;

            PickupState pickup = pickups[slot];
            if (!pickup.Available || !world.TryGetPlayerPosition(player, out Vector3 position))
                return;

            // A little slack: the host sees other players' avatars slightly behind where they are.
            float reach = config.PickupRadius + 0.75f;
            Vector3 offset = position - pickup.Position;
            if (Mathf.Abs(offset.y) > MaxVerticalReach)
                return;
            offset.y = 0f;
            if (offset.sqrMagnitude > reach * reach)
                return;

            PickupKind kind = PickupVariants.KindOf(pickup.Variant);
            if (referee.TryPickUp(player, kind) != SabotageDenial.None)
                return;

            pickup.Available = false;
            pickup.ExpiresAt = 0d;
            pickups[slot] = pickup;
            trickle.Free(slot); // A taken item is replaced only by the trickle: a later item in some free slot.
            if (kind == PickupKind.Chainsaw)
                SyncChainsawHolders(); // Block the chainsaw slot right away before UpdateTrickle runs this frame.
        }

        // ---------- Broadcasts (host → peers) ----------

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void LaunchRpc(ProjectileLaunch launch) => Launched?.Invoke(launch);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void ImpactRpc(ProjectileImpact impact) => Impacted?.Invoke(impact);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void BatSwingRpc(BatSwingResult result) => BatSwung?.Invoke(result);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void NeedleRpc(NeedleResult result) => NeedleUsed?.Invoke(result);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void ChainsawRpc(ChainsawResult result) => ChainsawUsed?.Invoke(result);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void ThrownRpc(PlayerThrown thrown) => PlayerThrownEvent?.Invoke(thrown);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void DeniedRpc(ushort requestId, SabotageDenial denial, SabotageKind kind, RpcParams rpcParams) => ThrowDenied?.Invoke(requestId, denial, kind);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void AmmoRpc(NetSabotageAmmo ammo, RpcParams rpcParams)
        {
            LocalAmmo = ammo.ToAmmo();
            LocalAmmoChanged?.Invoke();
        }

        // ---------- Host loop ----------

        private void Update()
        {
            if (!IsSpawned || !IsServer)
                return;

            if (referee == null)
            {
                TryInitializeServer();
                if (referee == null)
                    return;
            }

            double now = ServerTime;
            AdvanceFlights(now);
            referee.HealNecks(now);
            referee.HealConfusion(now);
            referee.HealShrink(now);
            UpdateTrickle(now);
            PruneClouds(now);
            FlushAmmo();
        }

        private void TryInitializeServer()
        {
            machine = controller.Machine;
            if (machine == null)
                return;

            int seed = Environment.TickCount;
            random = new System.Random(seed);
            referee = new SabotageReferee(machine, config.Rules, seed ^ 0x5AB0);
            cloudSet = new StinkCloudSet(config.MaxClouds, config.StinkSeconds, config.CloudEarlyFadeSeconds);
            referee.AmmoChanged += MarkDirty;
            referee.BatChanged += HandleBatChanged;
            referee.BatLost += HandleBatLost;
            referee.CarryChanged += HandleCarryChanged;
            referee.NeckChanged += HandleNeckChanged;
            referee.ConfusionChanged += HandleConfusionChanged;
            referee.ShrinkChanged += HandleShrinkChanged;
            machine.PhaseChanged += HandlePhaseChanged;
            machine.RosterChanged += HandleRosterChanged;
            machine.SettingsChanged += RefreshPickupAvailability;
            machine.PlayerGuessed += HandlePlayerGuessed;

            // Slots: tomato props, poop piles, shake bombs, needles, serum, neck bombs, potions, chainsaw, coins, then the bat (always last). They start
            // empty: items appear one at a time (the trickle) once someone has guessed the word.
            int slots = config.BatSlot + 1;
            var weights = new List<float>(slots);
            for (int i = 0; i < slots; i++)
            {
                weights.Add(config.SlotWeight(i));
                pickups.Add(new PickupState { Available = false, Variant = VariantForSlot(i) });
            }
            trickle = new PickupTrickle(weights, config.PickupSpawnIntervalSeconds, config.PickupLifetimeSeconds, config.MaxPickupsOnMap,
                new System.Random(seed ^ 0x7121), config.PickupStartBurst);
            RefreshPickupAvailability();
            HandleRosterChanged();
        }

        private void HandlePhaseChanged()
        {
            referee.HandlePhaseChanged();
            ClearPickups(); // Every turn starts with an empty map (and ends with one).
            if (machine.Phase != MatchPhase.Drawing)
            {
                flights.Clear(); // The turn is over: anything still in the air lands harmlessly on every screen anyway.
                ClearClouds();   // The stink ends with the turn.
            }
        }

        private void AdvanceFlights(double now)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                ProjectileLaunch launch = flight.Launch;
                float time = Mathf.Min((float)(now - launch.LaunchTime), config.MaxFlightLifetime);
                Vector3 from = ThrowArc.Position(launch.Origin, launch.Velocity, config.Gravity, flight.LastTime);
                Vector3 to = ThrowArc.Position(launch.Origin, launch.Velocity, config.Gravity, time);
                flight.LastTime = time;

                if (world.Cast(from, to, config.HitRadius, launch.Thrower, out SabotageCastHit hit))
                {
                    flights.RemoveAt(i);
                    Land(launch, hit, now);
                }
                else if (time >= config.MaxFlightLifetime || to.y < -2f)
                {
                    flights.RemoveAt(i);
                    ImpactRpc(new ProjectileImpact { Id = launch.Id, Kind = ImpactKind.Expired, Projectile = launch.Kind, Point = to });
                }
            }
        }

        private void Land(ProjectileLaunch launch, SabotageCastHit hit, double now)
        {
            var impact = new ProjectileImpact
            {
                Id = launch.Id,
                Kind = hit.Player.IsValid ? ImpactKind.Avatar : ImpactKind.Environment,
                Projectile = launch.Kind,
                TargetValue = hit.Player.Value,
                Point = hit.Point,
                Normal = hit.Normal
            };

            if (launch.Kind == SabotageKind.NeckBomb)
            {
                impact.Applied = BlastNecks(launch, hit, now);
            }
            else if (hit.Player.IsValid)
            {
                impact.Applied = referee.ResolveHit(launch.Id, hit.Player, now, out float shakeSeconds);
                impact.ShakeSeconds = shakeSeconds;
            }
            ImpactRpc(impact);

            // Poop stinks wherever it lands: on the floor, a wall or a player (whether or not the hit counted).
            if (launch.Kind == SabotageKind.Poop)
                AddCloud(world.GroundAt(hit.Point), now);
        }

        // ---------- Neck bomb (host) ----------

        /// <summary>The bomb went off at the landing point: everyone still guessing within reach gets a broken neck. True if anyone did.</summary>
        private bool BlastNecks(ProjectileLaunch launch, SabotageCastHit hit, double now)
        {
            float radius = config.NeckBlastRadius + 0.5f; // The host sees other players slightly behind where they are.
            bool any = false;
            foreach (PlayerId player in machine.Players)
            {
                bool inReach = player == hit.Player;
                if (!inReach && world.TryGetPlayerPosition(player, out Vector3 position))
                    inReach = (position + Vector3.up * 0.9f - hit.Point).sqrMagnitude <= radius * radius;
                if (inReach)
                    any |= referee.ResolveBlast(launch.Id, player, now, out _);
            }
            return any;
        }

        /// <summary>Keeps the replicated list of broken necks in step with the referee.</summary>
        private void HandleNeckChanged(PlayerId player)
        {
            double until = referee.NeckBrokenUntil(player);
            int index = -1;
            for (int i = 0; i < necks.Count; i++)
            {
                if (necks[i].PlayerValue == player.Value)
                    index = i;
            }

            if (until <= 0d)
            {
                if (index >= 0)
                    necks.RemoveAt(index);
                return;
            }

            var state = new NeckState { PlayerValue = player.Value, EndTime = until };
            if (index >= 0)
                necks[index] = state;
            else
                necks.Add(state);
        }

        private void HandleNecksListChanged(NetworkListEvent<NeckState> change) => NecksChanged?.Invoke();

        /// <summary>Keeps the replicated list of reversed controls in step with the referee.</summary>
        private void HandleConfusionChanged(PlayerId player)
        {
            double until = referee.ConfusedUntil(player);
            int index = -1;
            for (int i = 0; i < confusions.Count; i++)
            {
                if (confusions[i].PlayerValue == player.Value)
                    index = i;
            }

            if (until <= 0d)
            {
                if (index >= 0)
                    confusions.RemoveAt(index);
                return;
            }

            var state = new ConfusionState { PlayerValue = player.Value, EndTime = until };
            if (index >= 0)
                confusions[index] = state;
            else
                confusions.Add(state);
        }

        private void HandleConfusionsListChanged(NetworkListEvent<ConfusionState> change) => ConfusionsChanged?.Invoke();

        /// <summary>Keeps the replicated list of chainsaw victims in step with the referee.</summary>
        private void HandleShrinkChanged(PlayerId player)
        {
            double until = referee.ShrunkUntil(player);
            double legsUntil = referee.LegsCutUntil(player);
            int index = -1;
            for (int i = 0; i < shrinks.Count; i++)
            {
                if (shrinks[i].PlayerValue == player.Value)
                    index = i;
            }

            if (until <= 0d && legsUntil <= 0d)
            {
                if (index >= 0)
                    shrinks.RemoveAt(index);
                return;
            }

            var state = new ShrinkState { PlayerValue = player.Value, EndTime = until, LegsCutEndTime = legsUntil };
            if (index >= 0)
                shrinks[index] = state;
            else
                shrinks.Add(state);
        }

        private void HandleShrinksListChanged(NetworkListEvent<ShrinkState> change) => ShrinksChanged?.Invoke();

        private void HandleChainsawHoldersChanged(NetworkListEvent<ulong> change) => ChainsawHoldersChanged?.Invoke();

        /// <summary>
        /// Keeps the replicated list of chainsaw holders in step with the ledger, and keeps the trickle from putting a second chainsaw on the
        /// map while someone holds one (the chainsaw is like the bat: one at a time).
        /// </summary>
        private void SyncChainsawHolders()
        {
            for (int i = chainsawHolders.Count - 1; i >= 0; i--)
            {
                var player = new PlayerId(chainsawHolders[i]);
                if (!machine.IsPlayer(player) || !referee.Ledger.HasChainsaw(player))
                    chainsawHolders.RemoveAt(i);
            }
            foreach (PlayerId player in machine.Players)
            {
                if (referee.Ledger.HasChainsaw(player) && !HasChainsaw(player))
                    chainsawHolders.Add(player.Value);
            }

            if (trickle == null)
                return;
            for (int slot = config.FirstChainsawSlot; slot < config.FirstCoinSlot; slot++)
                trickle.SetBlocked(slot, chainsawHolders.Count > 0);
        }

        // ---------- Stink clouds (host) ----------

        private void AddCloud(Vector3 position, double now)
        {
            idScratch.Clear();
            StinkCloud cloud = cloudSet.Add(position, now, idScratch);
            foreach (int id in idScratch)
            {
                if (cloudSet.TryGet(id, out StinkCloud cut))
                    SetCloudEntry(cut);
            }
            clouds.Add(ToNet(cloud));
        }

        private void PruneClouds(double now)
        {
            if (now < nextCloudPrune)
                return;
            nextCloudPrune = now + 0.25d;

            foreach (int id in cloudSet.Prune(now))
                RemoveCloudEntry(id);
        }

        private void ClearClouds()
        {
            cloudSet.Clear();
            if (clouds.Count > 0)
                clouds.Clear();
        }

        private void SetCloudEntry(StinkCloud cloud)
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i].Id == cloud.Id)
                {
                    clouds[i] = ToNet(cloud);
                    return;
                }
            }
        }

        private void RemoveCloudEntry(int id)
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i].Id == id)
                {
                    clouds.RemoveAt(i);
                    return;
                }
            }
        }

        private static CloudState ToNet(StinkCloud cloud) => new()
        {
            Id = (ushort)cloud.Id,
            Position = cloud.Position,
            StartTime = cloud.StartTime,
            EndTime = cloud.EndTime,
            Fading = cloud.Fading
        };

        // ---------- Pickups and the bat (host) ----------

        /// <summary>Items come one at a time after the first correct guess of a turn; old ones vanish, and the oldest makes room at the cap.</summary>
        private void UpdateTrickle(double now)
        {
            if (!referee.PickupsActive)
                return;

            vanishedScratch.Clear();
            int spawn = trickle.Step(now, vanishedScratch);
            foreach (int slot in vanishedScratch)
                ClearSlot(slot);
            if (spawn >= 0 && !PlacePickup(spawn))
                trickle.Free(spawn); // No free spot right now: try another slot at the next tick.
        }

        private void HandlePlayerGuessed(PlayerId player, int points)
        {
            // A carried guesser who just guessed becomes a saboteur and must be released immediately.
            referee.ReleaseIfCarried(player);
            if (machine.Phase == MatchPhase.Drawing && referee.PickupsActive && !trickle.Active)
                trickle.Start(ServerTime);
        }

        /// <summary>Takes one item off the map (no player took it).</summary>
        private void ClearSlot(int slot)
        {
            PickupState pickup = pickups[slot];
            if (!pickup.Available && pickup.ExpiresAt == 0d)
                return;
            pickup.Available = false;
            pickup.ExpiresAt = 0d;
            pickups[slot] = pickup;
        }

        /// <summary>Empties the map and stops the trickle (a turn began or ended, or sabotage was switched off).</summary>
        private void ClearPickups()
        {
            trickle.Stop();
            for (int i = 0; i < pickups.Count; i++)
                ClearSlot(i);
        }

        /// <summary>Puts the slot's item at a fresh random spot. False if no free spot was found.</summary>
        private bool PlacePickup(int slot)
        {
            spotScratch.Clear();
            for (int i = 0; i < pickups.Count; i++)
            {
                if (i != slot && pickups[i].Available)
                    spotScratch.Add(pickups[i].Position);
            }

            if (!world.TryPickPickupSpot(random, spotScratch, config.PickupSpacing, out Vector3 spot))
                return false;

            pickups[slot] = new PickupState
            {
                Position = spot,
                Available = true,
                Variant = VariantForSlot(slot),
                ExpiresAt = trickle.ExpiresAt(slot)
            };
            return true;
        }

        private byte VariantForSlot(int slot)
        {
            if (slot == config.BatSlot)
                return PickupVariants.Bat;
            if (slot >= config.FirstCoinSlot)
                return PickupVariants.Coin;
            if (slot >= config.FirstChainsawSlot)
                return PickupVariants.Chainsaw;
            if (slot >= config.FirstPotionSlot)
                return PickupVariants.Potion;
            if (slot >= config.FirstNeckBombSlot)
                return PickupVariants.NeckBomb;
            if (slot >= config.FirstSerumSlot)
                return PickupVariants.Serum;
            if (slot >= config.FirstNeedleSlot)
                return PickupVariants.Needle;
            if (slot >= config.FirstBombSlot)
                return PickupVariants.ShakeBomb;
            if (slot >= config.FirstPoopSlot)
                return PickupVariants.PoopPile;
            return (byte)random.Next(Mathf.Clamp(pickupVariants, 1, PickupVariants.PoopPile));
        }

        /// <summary>The bat was put down: it lies where the holder stood.</summary>
        private void PlaceBatAt(Vector3 position)
        {
            int slot = BatSlot;
            if (slot >= pickups.Count)
                return;

            trickle.PlaceLasting(slot); // A put-down bat stays until someone takes it or the turn ends.
            pickups[slot] = new PickupState { Position = position, Available = referee.PickupsActive, Variant = PickupVariants.Bat };
        }

        private void HandleBatChanged()
        {
            batHolder.Value = referee.BatHolder.Value;
            trickle?.SetBlocked(BatSlot, referee.BatIsHeld); // The trickle cannot hand out the bat while someone has it.
        }

        /// <summary>The referee started or ended a carry: keep the replicated list in step, and launch a thrown player.</summary>
        private void HandleCarryChanged(PlayerId carrier, PlayerId target, bool carrying, bool thrown)
        {
            if (carrying)
            {
                carries.Add(new CarryState { CarrierValue = carrier.Value, TargetValue = target.Value });
                world.GrantSpeedGrace(target, 120f); // Held overhead the target moves with the carrier, not by walking.
                return;
            }

            for (int i = carries.Count - 1; i >= 0; i--)
            {
                if (carries[i].CarrierValue == carrier.Value)
                    carries.RemoveAt(i);
            }

            if (thrown)
            {
                world.GrantSpeedGrace(target, config.ThrownTumbleSeconds + 3f);
                ThrownRpc(new PlayerThrown
                {
                    ThrowerValue = carrier.Value,
                    TargetValue = target.Value,
                    Direction = pendingThrow,
                    Meters = config.SerumThrowMeters,
                    TumbleSeconds = config.ThrownTumbleSeconds
                });
            }
            else
            {
                world.GrantSpeedGrace(target, 1.5f);
            }
        }

        /// <summary>Keeps the replicated "has drunk the serum" list in step with the ledger.</summary>
        private void UpdateSerumList(PlayerId player)
        {
            bool active = machine != null && machine.IsPlayer(player) && referee.Ledger.IsSerumActive(player);
            int index = -1;
            for (int i = 0; i < serumUsers.Count; i++)
            {
                if (serumUsers[i] == player.Value)
                    index = i;
            }

            if (active && index < 0)
                serumUsers.Add(player.Value);
            else if (!active && index >= 0)
                serumUsers.RemoveAt(index);
        }

        private void HandleBatLost(BatLoss how, PlayerId holder)
        {
            int slot = BatSlot;
            if (slot >= pickups.Count)
                return;

            switch (how)
            {
                case BatLoss.Dropped:
                    Vector3 where = world.TryGetPlayerPosition(holder, out Vector3 position) ? world.GroundAt(position + Vector3.up) : pickups[slot].Position;
                    PlaceBatAt(where);
                    break;
                default: // Broken, or returned at the end of the turn: it is off the map and can turn up again with the trickle.
                    trickle.Free(slot);
                    ClearSlot(slot);
                    break;
            }
        }

        /// <summary>Sabotage off (or no match): nothing lies on the map.</summary>
        private void RefreshPickupAvailability()
        {
            if (!referee.PickupsActive)
                ClearPickups();
        }

        // ---------- Ammo (host) ----------

        private void MarkDirty(PlayerId player)
        {
            if (!player.IsValid)
                return;
            dirtyAmmo.Add(player);
            UpdateSerumList(player);
        }

        private void HandleRosterChanged()
        {
            // Clean up any player who left the match before marking current players dirty.
            dirtyScratch.Clear();
            foreach (PlayerId existing in knownPlayers)
            {
                if (!machine.IsPlayer(existing))
                    dirtyScratch.Add(existing);
            }
            foreach (PlayerId departed in dirtyScratch)
            {
                knownPlayers.Remove(departed);
                referee.RemovePlayer(departed);
                UpdateSerumList(departed);
            }
            if (dirtyScratch.Count > 0)
                SyncChainsawHolders();

            foreach (PlayerId player in machine.Players)
            {
                knownPlayers.Add(player);
                dirtyAmmo.Add(player);
            }
        }

        private void FlushAmmo()
        {
            if (dirtyAmmo.Count == 0)
                return;

            dirtyScratch.Clear();
            dirtyScratch.AddRange(dirtyAmmo);
            dirtyAmmo.Clear();
            foreach (PlayerId player in dirtyScratch)
            {
                if (session.TryGetPlayer(player, out SessionPlayer sessionPlayer))
                    AmmoRpc(NetSabotageAmmo.From(referee.AmmoOf(player)), RpcTarget.Single(sessionPlayer.ClientId, RpcTargetUse.Temp));
                else
                    referee.RemovePlayer(player);
            }
            SyncChainsawHolders();
        }

        // ---------- Helpers ----------

        private void HandlePickupsChanged(NetworkListEvent<PickupState> change) => PickupsChanged?.Invoke();

        private void HandleCloudsChanged(NetworkListEvent<CloudState> change) => CloudsChanged?.Invoke();

        private void HandleBatHolderChanged(ulong previous, ulong current) => BatHolderChanged?.Invoke();

        private void HandleCarriesChanged(NetworkListEvent<CarryState> change) => CarriesChanged?.Invoke();

        private void HandleSerumUsersChanged(NetworkListEvent<ulong> change) => SerumUsersChanged?.Invoke();

        private bool TryGetPlayerId(ulong clientId, out PlayerId player)
        {
            bool found = session.TryGetPlayerByClientId(clientId, out SessionPlayer sessionPlayer);
            player = sessionPlayer.PlayerId;
            return found;
        }
    }
}
