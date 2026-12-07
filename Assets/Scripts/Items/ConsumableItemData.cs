using UnityEngine;

[CreateAssetMenu(fileName = "New Consumable", menuName = "Inventory/Consumable Item Data")]
public class ConsumableItemData : ItemData
{
    [Header("Consumable Stats")]
    public int healAmount;

    public override string GetStatText()
    {
        return healAmount > 0 ? $"+{healAmount} Health" : string.Empty;
    }

    public virtual void Use(PlayerController player)
    {
        if (healAmount > 0)
        {
            player.Heal(healAmount);
        }
    }
}
