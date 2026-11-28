using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using Shooter.Runtime;

namespace Shooter.Editor
{
    public sealed class StringsAudit : IReplacementAuditCheck
    {
        public void Check(ICollection<ReplacementAuditFinding> findings)
        {
            var strings = AuditedStrings.Read(GameLanguages.All, Localizer.ReadResources, findings);
            CheckStringKeys(strings, findings);
            CheckWeaponNames(ReplacementAudit.LoadAssets<WeaponDefinition>(), strings, findings);
        }

        public static void CheckStringKeys(AuditedStrings strings, ICollection<ReplacementAuditFinding> findings)
        {
            if (strings == null)
            {
                throw new ArgumentNullException(nameof(strings));
            }

            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            var languages = strings.ReadableLanguages;
            var allKeys = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var language in languages)
            {
                allKeys.UnionWith(strings.KeysOf(language));
            }

            foreach (var key in allKeys)
            {
                foreach (var language in languages)
                {
                    if (strings.TryGetTable(language, key, out _))
                    {
                        continue;
                    }

                    var holder = languages.First(other => strings.TryGetTable(other, key, out _));
                    strings.TryGetTable(holder, key, out var table);
                    findings.Add(new ReplacementAuditFinding(
                        ReplacementAuditArea.Strings,
                        GameLanguages.Code(language),
                        $"key '{key}' is missing ({GameLanguages.Code(holder)} has it in '{table}')"));
                }
            }
        }

        public static void CheckWeaponNames(
            IEnumerable<WeaponDefinition> weapons,
            AuditedStrings strings,
            ICollection<ReplacementAuditFinding> findings)
        {
            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            if (strings == null)
            {
                throw new ArgumentNullException(nameof(strings));
            }

            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            var named = new List<KeyValuePair<WeaponDefinition, string>>();
            foreach (var weapon in weapons)
            {
                if (weapon == null)
                {
                    continue;
                }

                var nameKey = weapon.NameKey.Trim();
                // キーの無い武器は ReplacementAudit.CheckWeapons が出す
                if (nameKey.Length == 0)
                {
                    continue;
                }

                named.Add(new KeyValuePair<WeaponDefinition, string>(weapon, nameKey));
            }

            var nameKeys = named.Select(pair => pair.Value).ToList();
            var languages = strings.ReadableLanguages;
            var missingByLanguage = new List<HashSet<string>>(languages.Count);
            foreach (var language in languages)
            {
                var check = TextKeyCheck.Compare(nameKeys, strings.KeysOf(language));
                missingByLanguage.Add(new HashSet<string>(check.Missing, StringComparer.Ordinal));
            }

            // 武器ごと・言語ごとの順で出すのは、同じキーの武器が並んでもそれぞれの持ち場で直せるようにするため。
            foreach (var pair in named)
            {
                for (var i = 0; i < languages.Count; i++)
                {
                    if (missingByLanguage[i].Contains(pair.Value))
                    {
                        findings.Add(new ReplacementAuditFinding(
                            ReplacementAuditArea.Strings,
                            ReplacementAudit.WhereIs(pair.Key),
                            $"name key '{pair.Value}' is missing from the {GameLanguages.Code(languages[i])} strings"));
                    }
                }
            }
        }
    }
}
