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
    /// Networked sabotage. Clients ask to throw or pick up; the host checks the rules (<see cref="SabotageReferee"/>),
    /// launches accepted throws to everyone as one message, simulates the flight itself to find what it hits, and
    /// announces the impact. Pickup slots are a replicated list. Every peer gets events for the visuals and HUD;
    /// nothing here touches avatars, cameras or UI directly.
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
        [Tooltip("Number of prop variants pickups can show.")]
        [SerializeField] private int pickupVariants = 3;

        private NetworkList<PickupState> pickups;
        private NetworkSessionBehaviour session;

        // Host only.
        private readonly List<Flight> flights = new();
        private readonly HashSet<PlayerId> dirtyAmmo = new();
        private readonly List<PlayerId> dirtyScratch = new();
        private readonly List<Vector3> spotScratch = new();
        private readonly List<double> respawnAt = new();
        private SabotageReferee referee;
        private MatchStateMachine machine;
        private System.Random random;
        private ushort nextFlightId;

        // Every peer.
        private ushort nextRequestId;

        /// <summary>A throw was launched (every peer, including the thrower).</summary>
        public event Action<ProjectileLaunch> Launched;
        /// <summary>A projectile landed (every peer).</summary>
        public event Action<ProjectileImpact> Impacted;
        /// <summary>The host refused one of this machine's throw requests (the request id).</summary>
        public event Action<ushort, SabotageDenial> ThrowDenied;
        public event Action LocalAmmoChanged;
        public event Action PickupsChanged;

        public SabotageConfig Config => config;
        public SabotageAmmo LocalAmmo { get; private set; }
        public PlayerId LocalPlayerId => session != null ? session.LocalPlayerId : default;
        public bool Enabled => state.IsActive && state.Settings.Sabotage != SabotageMode.Off;
        /// <summary>Effect strength from the lobby setting (1 normal, lower for Low, 0 off).</summary>
        public float Intensity => state.IsActive ? config.IntensityFor(state.Settings.Sabotage) : 0f;
        public double ServerTime => IsSpawned ? NetworkManager.ServerTime.Time : 0d;
        public int PickupCount => pickups.Count;
        public PickupState GetPickup(int slot) => pickups[slot];

        /// <summary>Host only: the throw log (who threw at whom), for later features.</summary>
        public SabotageLog ServerLog => referee?.Log;

        private void Awake()
        {
            pickups = new NetworkList<PickupState>();
        }

        public override void OnNetworkSpawn()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            pickups.OnListChanged += HandlePickupsChanged;
            if (IsServer)
                pickups.Clear();
            PickupsChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            pickups.OnListChanged -= HandlePickupsChanged;
            if (machine != null)
            {
                machine.PhaseChanged -= HandlePhaseChanged;
                machine.RosterChanged -= MarkAllDirty;
                machine.SettingsChanged -= RefreshPickupAvailability;
            }
            if (referee != null)
                referee.AmmoChanged -= MarkDirty;
            referee = null;
            machine = null;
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
            if (!IsSpawned || !Enabled || ServerTime < LocalAmmo.CooldownEndsAt)
                return false;
            if (kind == SabotageKind.ShakeBomb ? LocalAmmo.ShakeBombs <= 0 : LocalAmmo.TotalTomatoes <= 0)
                return false;

            requestId = ++nextRequestId;
            ThrowRpc(kind, origin, aimPoint, requestId);
            return true;
        }

        public void RequestPickUp(int slot)
        {
            if (IsSpawned && slot >= 0 && slot < pickups.Count)
                PickUpRpc((byte)slot);
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(SabotageKind kind, Vector3 origin, Vector3 aimPoint, ushort requestId, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (referee == null || !TryGetPlayerId(sender, out PlayerId thrower))
                return;
            if (!world.TryGetPlayerPosition(thrower, out Vector3 avatarPosition))
            {
                DeniedRpc(requestId, SabotageDenial.Disabled, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            double now = ServerTime;
            SabotageDenial denial = referee.TryThrow(thrower, kind, now, out int throwId);
            if (denial != SabotageDenial.None)
            {
                DeniedRpc(requestId, denial, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            // Trust the client's hand position only near its avatar (as the host sees it), and cap the range.
            Vector3 chest = avatarPosition + Vector3.up;
            if ((origin - chest).sqrMagnitude > config.OriginTolerance * config.OriginTolerance)
                origin = chest;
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
            offset.y = 0f;
            if (offset.sqrMagnitude > reach * reach)
                return;

            if (referee.TryPickUp(player) != SabotageDenial.None)
                return;

            pickup.Available = false;
            pickups[slot] = pickup;
            respawnAt[slot] = ServerTime + config.PickupRespawnSeconds;
        }

        // ---------- Broadcasts (host → peers) ----------

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void LaunchRpc(ProjectileLaunch launch) => Launched?.Invoke(launch);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void ImpactRpc(ProjectileImpact impact) => Impacted?.Invoke(impact);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void DeniedRpc(ushort requestId, SabotageDenial denial, RpcParams rpcParams) => ThrowDenied?.Invoke(requestId, denial);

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
            RespawnPickups(now);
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
            referee.AmmoChanged += MarkDirty;
            machine.PhaseChanged += HandlePhaseChanged;
            machine.RosterChanged += MarkAllDirty;
            machine.SettingsChanged += RefreshPickupAvailability;

            respawnAt.Clear();
            for (int i = 0; i < config.ActivePickups; i++)
            {
                respawnAt.Add(0d);
                pickups.Add(new PickupState { Available = false });
                PlacePickup(i);
            }
            RefreshPickupAvailability();
            MarkAllDirty();
        }

        private void HandlePhaseChanged()
        {
            referee.HandlePhaseChanged();
            RefreshPickupAvailability();
            if (machine.Phase != MatchPhase.Drawing)
                flights.Clear(); // The turn is over: anything still in the air lands harmlessly on every screen anyway.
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

            if (hit.Player.IsValid)
            {
                impact.Applied = referee.ResolveHit(launch.Id, hit.Player, now, out float shakeSeconds);
                impact.ShakeSeconds = shakeSeconds;
            }
            ImpactRpc(impact);
        }

        // ---------- Pickups (host) ----------

        private void RespawnPickups(double now)
        {
            if (!referee.PickupsActive)
                return;

            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i].Available || respawnAt[i] <= 0d || now < respawnAt[i])
                    continue;
                PlacePickup(i);
            }
        }

        /// <summary>Moves a slot to a fresh random spot and makes it available.</summary>
        private void PlacePickup(int slot)
        {
            spotScratch.Clear();
            for (int i = 0; i < pickups.Count; i++)
            {
                if (i != slot && pickups[i].Available)
                    spotScratch.Add(pickups[i].Position);
            }

            if (!world.TryPickPickupSpot(random, spotScratch, config.PickupSpacing, out Vector3 spot))
            {
                respawnAt[slot] = ServerTime + 2d; // Try again shortly (e.g. everything crowded).
                return;
            }

            respawnAt[slot] = 0d;
            pickups[slot] = new PickupState
            {
                Position = spot,
                Available = referee == null || referee.PickupsActive,
                Variant = (byte)random.Next(Mathf.Max(1, pickupVariants))
            };
        }

        /// <summary>Pickups show during a match with sabotage on; the lobby (or sabotage off) hides them all.</summary>
        private void RefreshPickupAvailability()
        {
            bool enabled = referee.PickupsActive;
            for (int i = 0; i < pickups.Count; i++)
            {
                PickupState pickup = pickups[i];
                if (enabled && !pickup.Available && respawnAt[i] <= 0d)
                {
                    pickup.Available = true;
                    pickups[i] = pickup;
                }
                else if (!enabled && pickup.Available)
                {
                    pickup.Available = false;
                    pickups[i] = pickup;
                    respawnAt[i] = 0d;
                }
            }
        }

        // ---------- Ammo (host) ----------

        private void MarkDirty(PlayerId player) => dirtyAmmo.Add(player);

        private void MarkAllDirty()
        {
            foreach (PlayerId player in machine.Players)
                dirtyAmmo.Add(player);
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
                    AmmoRpc(NetSabotageAmmo.From(referee.Ledger.AmmoOf(player)), RpcTarget.Single(sessionPlayer.ClientId, RpcTargetUse.Temp));
                else
                    referee.RemovePlayer(player);
            }
        }

        // ---------- Helpers ----------

        private void HandlePickupsChanged(NetworkListEvent<PickupState> change) => PickupsChanged?.Invoke();

        private bool TryGetPlayerId(ulong clientId, out PlayerId player)
        {
            bool found = session.TryGetPlayerByClientId(clientId, out SessionPlayer sessionPlayer);
            player = sessionPlayer.PlayerId;
            return found;
        }
    }
}
