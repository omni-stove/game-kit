namespace GameKit.Core
{
    public sealed class WorldStateEntry
    {
        public WorldStateEntry(string sceneId, string objectId, string state)
        {
            WorldStateLedger.RequireId(sceneId, nameof(sceneId));
            WorldStateLedger.RequireId(objectId, nameof(objectId));
            WorldStateLedger.RequireState(state, nameof(state));
            SceneId = sceneId;
            ObjectId = objectId;
            State = state;
        }

        public string SceneId { get; }

        public string ObjectId { get; }

        public string State { get; }

        public override string ToString()
        {
            return SceneId + "/" + ObjectId + "=" + State;
        }
    }
}
