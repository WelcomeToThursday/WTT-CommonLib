using System;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;

namespace WTTClientCommonLib.Helpers;

public static class SortHelper
{
    public static void AddToSortOrder(this Type itemType, Type itemTypeToInsertAfter, int offset = 1)
    {
        InsertAfter(itemType, itemTypeToInsertAfter, offset);
    }

    public static int GetSortOrder(this Type itemType)
    {
        return ItemSorter._itemSuccessors.IndexOf(Il2CppType.From(itemType));
    }

    public static void Insert(int sortIndex, Type itemType)
    {
        ItemSorter._itemSuccessors.Insert(sortIndex, Il2CppType.From(itemType));
    }

    public static void SetIndex(int newIndex, Type itemType)
    {
        var list = ItemSorter._itemSuccessors;
        var nativeType = Il2CppType.From(itemType);
        var oldIndex = list.IndexOf(nativeType);

        if (oldIndex < 0)
        {
            LogHelper.LogWarn($"failed to set sort index for item {itemType} because it does not exist in sort order list");
            return;
        }

        newIndex = Math.Clamp(newIndex, 0, list.Count - 1);

        list.RemoveAt(oldIndex);

        if (newIndex > oldIndex)
        {
            newIndex--;
        }

        list.Insert(newIndex, nativeType);
    }

    public static void InsertAfter(Type itemType, Type itemToInsertAfter, int offset = 1)
    {
        var itemIndex = ItemSorter.IndexOf(Il2CppType.From(itemToInsertAfter));

        if (itemIndex < 0)
        {
            LogHelper.LogWarn(
                $"failed to add item type {itemType} to sort order because item type {itemToInsertAfter} doesn't exist in sort order list"
            );
            return;
        }

        ItemSorter._itemSuccessors.Insert(itemIndex + offset, Il2CppType.From(itemType));
    }
}
