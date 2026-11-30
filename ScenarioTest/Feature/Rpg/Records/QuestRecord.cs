using System.Collections.Frozen;
using Sdp.Attributes;

namespace ScenarioTest.Records.Rpg;

public sealed record KillGoal(
    [ForeignKey("MonsterTable", "Id")] MonsterId Monster,
    [Range(1, 999)] int Count);

public sealed record CollectGoal(
    [ForeignKey("ItemTable", "Id")] ItemRecord.ItemId Item,
    [Range(1, 999)] int Count);

public sealed record QuestReward(
    [ForeignKey("ItemTable", "Id")] ItemRecord.ItemId Item,
    [Range(1, 999)] int Count);

// 퀘스트. PrevQuestId 는 자기 테이블을 가리킨다.
[StaticDataRecord("Rpg", "Quests")]
public sealed partial record QuestRecord(
    [Key] QuestRecord.QuestId Id,

    string Title,

    [NullString("")]
    [ForeignKey("QuestTable", "Id")]
    QuestRecord.QuestId? PrevQuestId,

    KillGoal Kill,

    CollectGoal Collect,

    [Length(2)] FrozenSet<QuestReward> Rewards,

    [Range(1, 99)] byte RequiredLevel,

    [NullString("")] long? BonusGold,

    Rarity MinBonusRarity,

    [GreaterThanOrEqual(nameof(MinBonusRarity))]
    Rarity MaxBonusRarity) // enum 비교의 입력. 용의 둥지 행의 Rare, Legendary 는 선언 순서와 이름의 사전 순서가 반대다
{
    public record struct QuestId(int Value);
}
