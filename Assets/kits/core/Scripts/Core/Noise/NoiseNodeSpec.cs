namespace GameKit.Core
{
    public abstract class NoiseNodeSpec
    {
        // NoiseField は知っている節だけを組み立てるので、ほかのアセンブリからは節の種類を足させない。
        internal NoiseNodeSpec()
        {
        }

        public abstract NoiseNodeKind Kind { get; }
    }
}
