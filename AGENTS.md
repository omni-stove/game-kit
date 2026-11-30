Work the game engine by `.agents/refs/scriptability-rules.md`, and write READMEs and `docs/` by `.agents/refs/readme-rules.md`.

Keep an existing `.meta` file as it is while its asset remains.

Write scripts in sh.

Write tests and their expected values with each change, but do not run the Unity tests.

Write a code comment with `//`, only to say why the code is not written another way.

Put code any genre would use in `Assets/kits/core`. In kit code:

- Put a value a game would tune in data, with only its default in code, and read the configured value.
- Take visuals and sounds from a replaceable reference; build shapes in code only when it is empty.
- Keep game flow free of display text and of UI types, and keep asset display names as key strings in data.
- Look up content by Id or data, never by its name.
