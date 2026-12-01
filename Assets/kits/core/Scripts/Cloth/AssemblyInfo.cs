using System.Runtime.CompilerServices;

// ClothSelfCollisionMath は ClothSelfCollision.compute と式を揃えるための内部の型で、ゲームには見せずにテスト (GameKit.Cloth.Tests) だけが式を直に確かめる。
[assembly: InternalsVisibleTo("GameKit.Cloth.Tests")]
