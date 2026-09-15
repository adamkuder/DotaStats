namespace DotaStats.Application.Player;

public class PlayerSyncException(string message, Exception? innerException = null)
    : Exception(message, innerException);
