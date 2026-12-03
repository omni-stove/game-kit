using System.Runtime.CompilerServices;

// ClothSelfCollisionMath は ClothSelfCollision.compute と式を揃えるための内部の型で、ゲームには見せずにテストだけが式を直に確かめる。
[assembly: InternalsVisibleTo("GameKit.Cloth.Tests")]
// README が名指しする Profiler のサンプル名を、内部の型 ClothSelfCollisionGpu の定数と照らすため。
[assembly: InternalsVisibleTo("GameKit.Cloth.Editor.Tests")]
