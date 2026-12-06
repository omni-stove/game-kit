namespace Adv.Runtime
{
    public readonly struct BacklogLine
    {
        public BacklogLine(string speaker, string body)
        {
            Speaker = speaker ?? string.Empty;
            Body = body ?? string.Empty;
        }

        // 空なら地の文
        public string Speaker { get; }

        public string Body { get; }
    }
}
