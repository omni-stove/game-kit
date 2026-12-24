using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class SettingsMenuPageSpec
    {
        public SettingsMenuPageSpec(SettingsMenuPage page, IReadOnlyList<SettingsMenuItem> items)
        {
            Page = SpecGuard.Defined(page, nameof(page));
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            var copy = SpecLists.UniqueById(items, item => item.Id, nameof(items));
            var bindings = 0;
            foreach (var item in copy)
            {
                if (item.Kind == SettingsMenuItemKind.Open && item.Page == page)
                {
                    throw new ArgumentException("the " + page + " page must not open itself (item '" + item.Id + "')", nameof(items));
                }

                // 置き換えた後の割り当ての行の Id が重ならないよう、一覧の場所は 1 ページに 1 つにする。
                if (item.Kind == SettingsMenuItemKind.Bindings && ++bindings > 1)
                {
                    throw new ArgumentException("the " + page + " page lists the bindings more than once (item '" + item.Id + "')", nameof(items));
                }

                if (item.Kind == SettingsMenuItemKind.Binding)
                {
                    throw new ArgumentException(
                        "list the bindings with one " + nameof(SettingsMenuItemKind.Bindings) + " item instead of item '" + item.Id + "'", nameof(items));
                }
            }

            Items = Array.AsReadOnly(copy);
        }

        public SettingsMenuPage Page { get; }

        public IReadOnlyList<SettingsMenuItem> Items { get; }

        public bool ListsBindings
        {
            get
            {
                foreach (var item in Items)
                {
                    if (item.Kind == SettingsMenuItemKind.Bindings)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
