using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 内容の JSON をすべて読み、Content にまとめる。壊れたファイルや合わない参照は既定値に戻さず、ファイルの名前と項目の場所を付けた
    // TuningJsonException で断る。仲間や敵の一覧は既定値に戻すと別のゲームになってしまい、遊んでから気づくより読み込みで止めるほうが直しやすいため。
    // 見つからないファイルは書いていないものとし、その分の既定 (ステータスとレベル曲線と決まりはキットの既定、他は無し) を使う。
    public static class ContentJson
    {
        public static Content Read(Func<ContentFile, ContentSource> load)
        {
            if (load == null)
            {
                throw new ArgumentNullException(nameof(load));
            }

            var names = new Dictionary<ContentFile, string>();
            T ReadOne<T>(ContentFile file, Func<string, string, T> parse, T fallback)
            {
                var source = load(file);
                names[file] = source.Name;
                return source.Found ? parse(source.Text, source.Name) : fallback;
            }

            var stats = ReadOne(ContentFile.Stats, StatSheetJson.Parse, DefaultStats.Spec);
            var levelCurve = ReadOne(ContentFile.LevelCurve, LevelCurveJson.Parse, LevelCurveSpec.Default);
            var members = ReadOne<IReadOnlyList<MemberSpec>>(ContentFile.Members, MemberJson.Parse, null);
            var enemies = ReadOne<IReadOnlyList<EnemySpec>>(ContentFile.Enemies, EnemyJson.Parse, null);
            var skills = ReadOne<IReadOnlyList<SkillSpec>>(ContentFile.Skills, SkillJson.Parse, null);
            var items = ReadOne<IReadOnlyList<RpgItemSpec>>(ContentFile.Items, RpgItemJson.Parse, null);
            var gear = ReadOne(ContentFile.Gear, RpgGearJson.Parse, GearCatalog.Empty);
            var maps = ReadOne<IReadOnlyList<MapSpec>>(ContentFile.Maps, MapJson.Parse, null);
            var troops = ReadOne<IReadOnlyList<TroopSpec>>(ContentFile.Troops, TroopJson.Parse, null);
            var rules = ReadOne(ContentFile.Rules, RulesJson.Parse, RulesSpec.Default);

            try
            {
                return new Content(stats, levelCurve, members, enemies, skills, items, gear, maps, troops, rules);
            }
            catch (ContentReferenceException e)
            {
                var kind = "rpg " + ContentFiles.NameOf(e.File) + " JSON";
                var source = ServerDataJson.SourceOf(names[e.File], kind);
                throw new TuningJsonException(source, e.Item, kind + " '" + source + "' item '" + e.Item + "' is invalid: " + e.Problem, e);
            }
        }
    }
}
