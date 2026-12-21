using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>
    /// 진행 중인 런의 저장 내용. 칸(노드)에 들어가는 순간을 기준으로 남긴다.
    /// 콘텐츠는 모두 id로만 저장하고, 맵·보스·칸 안의 랜덤은 시드에서 다시 만든다.
    /// 필드와 리스트만 쓰므로 JsonUtility 같은 단순 직렬화기로 그대로 저장할 수 있다.
    /// </summary>
    [Serializable]
    public sealed class RunSave
    {
        public const int CurrentVersion = 7;   // 7: 넋 묶음, 6: 캐릭터, 2: 갈림길 지도 (지나온 길 저장), 3: 지도 구간 비율·갈림길 다양성·경로 보장·초반 넋, 4: 모양 후보 고르기·고개, 5: 시작 칸 수 (같은 시드라도 지도가 다르다)

        public int Version = CurrentVersion;
        public string CharacterId;     // 주인공 캐릭터 id (CharacterDef.Id)
        public int Seed;
        public bool FirstClear;
        public int StartAct;           // 막 바로 가기로 시작했으면 그 막 (테스트 런 표시)

        // 지도 모양을 정한 규칙 (불러올 때 지금 규칙과 다르면 이어할 수 없다. 0은 기록 전 저장)
        public int MapFloors;
        public int MapLanes;
        public int MapPaths;
        public int MapWeights;

        public int ActIndex;
        public int Floor;
        public int Sanity;
        public int MaxSanity;
        public int Gold;
        public int Dongti;
        public int RemoveCount;

        public List<string> Deck = new List<string>();
        public List<string> Relics = new List<string>();
        public List<string> Flags = new List<string>();
        public List<string> UsedEvents = new List<string>();

        public List<int> Path = new List<int>();   // 이번 막에서 지나온 칸 (층마다 MapNode.Index). 지도는 시드로 다시 만든다
        public int RevealedFloor = -1;  // 점괘로 넋이 보이는 층

        public int EnteredNode = -1;   // 이 층에서 들어간 칸 번호 (지금 고를 수 있는 칸 기준, -1이면 아직 고르는 중)
    }

    /// <summary>런과 상관없이 계속 남는 기록 (첫 클리어, 통계, 엔딩·복선 기록)</summary>
    [Serializable]
    public sealed class ProfileSave
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public bool SeasonCleared;     // 시즌을 한 번이라도 완주했는지 (false면 스토리 보스 고정)
        public int Runs;
        public int Wins;
        public List<string> Flags = new List<string>();   // 엔딩·진엔딩·복선 등 영구 기록
        public List<CharacterRecord> Characters = new List<CharacterRecord>();   // 캐릭터별 기록

        /// <summary>캐릭터 기록 (없으면 만든다)</summary>
        public CharacterRecord For(string characterId)
        {
            if (Characters == null) Characters = new List<CharacterRecord>();   // 예전 프로필
            var r = Characters.Find(x => x.Id == characterId);
            if (r == null) { r = new CharacterRecord { Id = characterId }; Characters.Add(r); }
            return r;
        }
    }

    /// <summary>캐릭터 하나의 기록</summary>
    [Serializable]
    public sealed class CharacterRecord
    {
        public string Id;
        public int Runs;
        public int Wins;
    }
}
