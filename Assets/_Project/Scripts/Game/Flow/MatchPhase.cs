namespace Scrubble.Game
{
    public enum MatchPhase : byte
    {
        Lobby,
        RoundIntro,
        ChoosingWord,
        Drawing,
        TurnResults,
        GameOver
    }

    public enum TurnEndReason : byte
    {
        None,
        AllGuessed,
        TimeUp,
        DrawerLeft
    }

    public enum LobbyReturnReason : byte
    {
        None,
        GameFinished,
        NotEnoughPlayers,
        HostRequested
    }

    public enum StartError : byte
    {
        None,
        NotInLobby,
        NotEnoughPlayers,
        PlayersNotReady,
        NotEnoughCustomWords
    }
}
