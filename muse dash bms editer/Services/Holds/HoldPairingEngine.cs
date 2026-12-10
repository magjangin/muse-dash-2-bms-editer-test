using System;
using System.Collections.Generic;
using System.Linq;
using bms_editer.Models;

namespace bms_editer.Services.Holds;

// 게임 프로파일의 규칙대로 노트에서 홀드 짝을 읽어낸다.
//
// Chart.Notes 를 바꾸지 않는다. 결과는 언제든 버리고 다시 만들 수 있는 파생 정보다.
// 편집할 때마다 통째로 다시 돈다. 부분 갱신은 캐시가 어긋나는 버그를 부르고,
// 실측 규모(수백 노트)에서는 전체 재계산이 눈에 띄지 않는다.
public static class HoldPairingEngine
{
    public static HoldPairingResult Pair(
        IReadOnlyList<BmsNote> notes,
        IReadOnlyDictionary<string, string> wavTexts,
        GameProfile? profile)
    {
        if (profile is null || profile.IsNone || profile.HoldRules.Count == 0 || notes.Count == 0)
            return HoldPairingResult.Empty;

        var links = new List<HoldLink>();
        var diagnostics = new List<HoldDiagnostic>();

        foreach (var rule in profile.HoldRules)
        {
            var channels = rule.Channels.Count > 0
                ? new HashSet<string>(rule.Channels, StringComparer.OrdinalIgnoreCase)
                : null;

            // 역할은 키음 번호만으로 정해진다. 노트마다 정규식을 돌리면 편집 한 번에 수천 번을 돈다.
            var roleOfKey = new Dictionary<string, (HoldRole Role, HoldRole Label)>(StringComparer.OrdinalIgnoreCase);

            var members = new List<HoldMember>();
            for (var index = 0; index < notes.Count; index++)
            {
                var note = notes[index];
                if (channels is not null && !channels.Contains(note.LaneId))
                    continue;

                if (!roleOfKey.TryGetValue(note.WavKey, out var classified))
                {
                    classified = HoldRoleClassifier.Classify(profile, rule, note, wavTexts);
                    roleOfKey[note.WavKey] = classified;
                }

                var (role, label) = classified;
                if (role == HoldRole.None)
                    continue;

                members.Add(new HoldMember(note, role, label, index));
            }

            if (members.Count == 0)
                continue;

            // 조건 블록(#RANDOM)의 갈래끼리는 절대 섞지 않는다. 한 번에 한 갈래만 연주되기 때문이다.
            var byChannel = rule.Scope == HoldScope.Channel;
            members.Sort((a, b) =>
            {
                var cmp = a.Note.BranchId.CompareTo(b.Note.BranchId);
                if (cmp != 0) return cmp;
                if (byChannel)
                {
                    cmp = StringComparer.OrdinalIgnoreCase.Compare(a.Note.LaneId, b.Note.LaneId);
                    if (cmp != 0) return cmp;
                }
                cmp = a.Note.Measure.CompareTo(b.Note.Measure);
                if (cmp != 0) return cmp;
                cmp = a.Note.Position.CompareTo(b.Note.Position);
                if (cmp != 0) return cmp;
                cmp = TieRank(rule, a).CompareTo(TieRank(rule, b));
                if (cmp != 0) return cmp;
                return a.Index.CompareTo(b.Index);
            });

            var groupBuffer = new List<HoldMember>();
            var cursor = 0;
            while (cursor < members.Count)
            {
                var head = members[cursor];
                var branchId = head.Note.BranchId;
                var laneId = head.Note.LaneId;

                groupBuffer.Clear();
                while (cursor < members.Count
                    && members[cursor].Note.BranchId == branchId
                    && (!byChannel || StringComparer.OrdinalIgnoreCase.Equals(members[cursor].Note.LaneId, laneId)))
                {
                    groupBuffer.Add(members[cursor]);
                    cursor++;
                }

                HoldPolicies.Apply(rule, groupBuffer, links, diagnostics);
            }
        }

        return new HoldPairingResult(links, diagnostics);
    }

    // 같은 자리에 시작과 끝이 겹칠 때의 순서. 줄을 세우는 방식만 시작을 앞에 둔다
    // (게임 코드가 그렇게 정렬한다). 나머지는 파일에 적힌 순서를 따른다.
    private static int TieRank(HoldRule rule, HoldMember member) =>
        rule.Policy == HoldPairingPolicy.FifoQueue && member.Role == HoldRole.Head ? 0 : 1;
}

internal enum HoldRole
{
    None,
    Head,
    Tail,

    // 순서로 짝짓는 규칙에서 "짝 수열에 들어가는 노트". 시작인지 끝인지는 순서가 정한다.
    Member,
}

internal readonly record struct HoldMember(BmsNote Note, HoldRole Role, HoldRole Label, int Index)
{
    public double Time => Note.Measure + Note.Position;
}
