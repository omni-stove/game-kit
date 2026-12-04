using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // シーンごとに 1 つ置き、そのシーンの PersistentObject だけを戻す。加算読み込みで別のシーンの配置物と Id が重なっても混ざらないようにするため。
    [DisallowMultipleComponent]
    public sealed class WorldStateRestorer : MonoBehaviour
    {
        public const string LogTag = "[Save]";

        [SerializeField, Tooltip("セーブデータに残るシーンの Id。シーンの名前を変えても記録が残るよう、名前とは別に決める")]
        private string _sceneId = string.Empty;

        // Unity は interface の欄を直列化できないので MonoBehaviour で持ち、IWorldStateSource かどうかは使うときに確かめる。
        [SerializeField, Tooltip("台帳を渡す IWorldStateSource を満たすコンポーネント。空ならシーンから探す")]
        private MonoBehaviour _source;

        [SerializeField, Tooltip("Start で台帳から状態を戻す。切ると、入口が Restore を呼ぶまで戻さない")]
        private bool _restoreOnStart = true;

        private IWorldStateSource _assigned;

        public string SceneId
        {
            get => _sceneId;
            set => _sceneId = value;
        }

        public bool RestoreOnStart
        {
            get => _restoreOnStart;
            set => _restoreOnStart = value;
        }

        // MonoBehaviour でない台帳の持ち主 (WorldStateStore など) も渡せるよう、欄とは別に持つ。
        public IWorldStateSource Source
        {
            get => _assigned ?? _source as IWorldStateSource;
            set
            {
                _assigned = value;
                _source = value as MonoBehaviour;
            }
        }

        private void Start()
        {
            if (!_restoreOnStart)
            {
                return;
            }

            if (!WorldStateLedger.IsValidId(_sceneId))
            {
                Debug.LogError($"{LogTag} WorldStateRestorer '{name}' に SceneId が設定されていないため、ワールドの状態を戻せません。", this);
                return;
            }

            if (_assigned == null && _source != null && !(_source is IWorldStateSource))
            {
                Debug.LogError(
                    $"{LogTag} WorldStateRestorer '{name}' の台帳の持ち主 '{_source.name}' ({_source.GetType().Name}) が IWorldStateSource を満たさないため、ワールドの状態を戻せません。",
                    this);
                return;
            }

            var source = Source ?? FindSource();
            if (source?.WorldState == null)
            {
                Debug.LogWarning($"{LogTag} シーン '{_sceneId}' に台帳を渡す IWorldStateSource がないため、ワールドの状態を戻しません。", this);
                return;
            }

            Restore(source.WorldState);
        }

        // FindObjectsByType でなく階層をたどるのは、見つかる順を階層の順に固定し、重複したときにどちらを使うかを実行ごとに変えないため。
        // 非アクティブな配置物も含めるのは、拾われて隠した物などにも記録を戻すため。
        public int Restore(WorldStateLedger ledger)
        {
            var objects = new List<PersistentObject>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                objects.AddRange(root.GetComponentsInChildren<PersistentObject>(true));
            }

            var restored = Restore(objects, _sceneId, ledger);
            Debug.Log($"{LogTag} シーン '{_sceneId}' の配置物 {objects.Count} 個のうち {restored} 個に状態を戻しました。", this);
            return restored;
        }

        public static int Restore(IEnumerable<PersistentObject> objects, string sceneId, WorldStateLedger ledger)
        {
            if (objects == null)
            {
                throw new ArgumentNullException(nameof(objects));
            }

            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (!WorldStateLedger.IsValidId(sceneId))
            {
                throw new ArgumentException("sceneId must not be empty", nameof(sceneId));
            }

            var seen = new Dictionary<string, PersistentObject>(StringComparer.Ordinal);
            var restored = 0;
            foreach (var target in objects)
            {
                if (target == null)
                {
                    continue;
                }

                if (!WorldStateLedger.IsValidId(target.Id))
                {
                    Debug.LogWarning($"{LogTag} シーン '{sceneId}' の配置物 '{target.name}' に Id が設定されていないため、状態を戻しません。", target);
                    continue;
                }

                // 重複した方を結び付けないのは、2 つの配置物が 1 つの記録を奪い合って、片方の状態が黙って消えないようにするため。
                if (seen.TryGetValue(target.Id, out var first))
                {
                    Debug.LogWarning(
                        $"{LogTag} シーン '{sceneId}' に Id '{target.Id}' の配置物が複数あります ('{first.name}', '{target.name}')。'{first.name}' だけに状態を戻します。",
                        target);
                    target.Unbind();
                    continue;
                }

                seen.Add(target.Id, target);
                target.Bind(ledger, sceneId);
                if (ledger.TryGet(sceneId, target.Id, out var state))
                {
                    target.ApplyRestored(state);
                    restored++;
                }
            }

            return restored;
        }

        // FindAnyObjectByType は interface を受けないので、有効な MonoBehaviour から探す。
        private static IWorldStateSource FindSource()
        {
            foreach (var candidate in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                if (candidate is IWorldStateSource source)
                {
                    return source;
                }
            }

            return null;
        }
    }
}
