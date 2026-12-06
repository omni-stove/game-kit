#!/usr/bin/env bats

setup() {
  script="$BATS_TEST_DIRNAME/scenes.sh"
  cd "$BATS_TEST_TMPDIR"
  mkdir -p Assets/kits/foo/Scripts/Editor Assets/kits/foo/Samples~/Demo/Scripts/Editor Assets/kits/foo/Tests/EditMode Assets/kits/bar/Samples~/Demo/Scripts/Editor Assets/Samples
  echo 'public const string MenuPath = "Tools/Game Kit/Foo/Build Scene";' >Assets/kits/foo/Scripts/Editor/SceneBuilder.cs
  echo 'public const string MenuPath = "Tools/Game Kit/Foo Demo/Build Scene";' >Assets/kits/foo/Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs
  echo 'public const string MenuPath = "Tools/Game Kit/Bar Demo/Build Scene";' >Assets/kits/bar/Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs
  echo 'public const string MenuPath = "Tools/Game Kit/Foo/Register Build Scenes";' >Assets/kits/foo/Scripts/Editor/BuildSceneList.cs
  echo 'Assert.That(builder, Does.Contain("const string MenuPath = \"Tools/Game Kit/Foo/Build Scene\""));' >Assets/kits/foo/Tests/EditMode/ReadmeTests.cs
  ln -s ../kits/foo/Samples~/Demo Assets/Samples/FooKitDemo
}

@test "lists each scene builder with its folder and where its sample is imported" {
  run sh "$script"
  [ "$status" -eq 0 ]
  [ "${lines[0]}" = "$(printf 'Tools/Game Kit/Bar Demo/Build Scene\tAssets/kits/bar/Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs\tAssets/kits/bar/Samples~/Demo\tnot imported')" ]
  [ "${lines[1]}" = "$(printf 'Tools/Game Kit/Foo Demo/Build Scene\tAssets/kits/foo/Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs\tAssets/kits/foo/Samples~/Demo\tAssets/Samples/FooKitDemo')" ]
  [ "${lines[2]}" = "$(printf 'Tools/Game Kit/Foo/Build Scene\tAssets/kits/foo/Scripts/Editor/SceneBuilder.cs\tAssets/kits/foo\t-')" ]
  [ "${#lines[@]}" -eq 4 ]
  [[ "${lines[3]}" == "Pick the scene the user means"* ]]
}

@test "keeps only the scenes every word matches, case ignored" {
  run sh "$script" foo DEMO
  [ "$status" -eq 0 ]
  [ "${#lines[@]}" -eq 2 ]
  [[ "${lines[0]}" == "Tools/Game Kit/Foo Demo/Build Scene"* ]]
  [[ "${lines[1]}" == "Pick the scene the user means"* ]]
}

@test "still says what to do next when nothing matches" {
  run sh "$script" nothing
  [ "$status" -eq 0 ]
  [ "${#lines[@]}" -eq 1 ]
  [[ "${lines[0]}" == "Pick the scene the user means"* ]]
}

@test "stops outside the repository" {
  rm -rf Assets
  run sh "$script"
  [ "$status" -eq 1 ]
  [[ "$output" == *"no Assets/kits here"* ]]
}
