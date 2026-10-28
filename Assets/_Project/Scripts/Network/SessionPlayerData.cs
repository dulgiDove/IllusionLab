using System;

namespace IllusionGame.Networking
{
    [Serializable]
    public sealed class SessionPlayerData
    {
        public string reconnectId;
        public ulong clientId;
        public string playerName;
        public int score;
        public bool connected;
        public double disconnectedServerTime;
        public bool hasSubmittedAnswer;
        public int currentAnswer = -1;
    }
}
