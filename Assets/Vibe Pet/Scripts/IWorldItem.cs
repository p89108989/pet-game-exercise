/// <summary>
/// 場景道具的通用介面，由 UIItemSpawner 在放開拖拽時呼叫。
/// 命中寵物則觸發效果，未命中則自行銷毀。
/// </summary>
public interface IWorldItem
{
    void TryUse();
}
