using System;
using System.Collections.Generic;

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
        public float currentNumericAnswer;
        public int sessionOrder;
        public int submittedMapSequence = -1;
        public int stageScoreGain;
        public readonly List<SessionStageResult> stageResults = new();
    }

    [Serializable]
    public sealed class SessionStageResult
    {
        public int mapSequence;
        public int mapId;
        public bool submitted;
        public bool correct;
        public int answer = -1;
        public float numericAnswer;
        public int resultType;
    }
}
