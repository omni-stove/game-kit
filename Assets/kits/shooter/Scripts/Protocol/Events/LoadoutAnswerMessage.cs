using GameKit.Net;
using Shooter.Core;

namespace Shooter.Protocol
{
    public sealed class LoadoutAnswerMessage : IMessage
    {
        public const byte CurrentVersion = 2;

        public const int MaxReasonBytes = 512;

        private static readonly int RejectionCount = System.Enum.GetValues(typeof(LoadoutRejection)).Length;

        public ushort Id => MessageIds.LoadoutAnswer;

        public byte Version => CurrentVersion;

        public bool Accepted { get; set; }

        // 画面には出さずログにだけ残す。英語の自由文で、選んだ言語の文にできないため。画面の文は Rejection から引く
        public string Reason { get; set; } = "";

        public LoadoutRejection Rejection { get; set; } = LoadoutRejection.None;

        public void Write(MessageWriter writer)
        {
            writer.WriteBool(Accepted);
            writer.WriteString(Accepted ? "" : Reason, MaxReasonBytes);
            writer.WriteByte((byte)CodeToWrite());
        }

        public void Read(MessageReader reader)
        {
            Accepted = reader.ReadBool();
            Reason = reader.ReadString(MaxReasonBytes, Reason);

            var rejection = (LoadoutRejection)reader.ReadByteBelow(RejectionCount, "loadout rejection");
            if (Accepted != (rejection == LoadoutRejection.None))
            {
                throw new MessageReadException(Accepted ? "an accepted loadout answer must not carry a rejection" : "a rejected loadout answer must carry a rejection");
            }

            Rejection = rejection;
        }

        // 理由を分けずに断った答えも、受け取った側が断りと分かるよう None では送らない
        private LoadoutRejection CodeToWrite()
        {
            if (Accepted)
            {
                return LoadoutRejection.None;
            }

            return Rejection == LoadoutRejection.None ? LoadoutRejection.Unspecified : Rejection;
        }
    }
}
