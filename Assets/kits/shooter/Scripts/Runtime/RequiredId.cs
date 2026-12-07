using UnityEngine;

namespace Shooter.Runtime
{
    // 空の Id を GameObject やアセットの名前で埋めないのは、名前を変えただけでログ・保存・照合の相手が変わってしまうため。
    public static class RequiredId
    {
        public static string Of(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
        }

        public static string Missing(string tag, string kind, string objectName)
        {
            return $"{tag} {kind} '{objectName}' has no id; set its Id";
        }

        public static bool Report(string id, string tag, string kind, Object owner)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                return true;
            }

            Debug.LogError(Missing(tag, kind, owner != null ? owner.name : string.Empty), owner);
            return false;
        }
    }
}
