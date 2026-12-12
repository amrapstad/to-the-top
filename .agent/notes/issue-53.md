# Implementation notes for #53


## Subtask 1: Animate camp sections and thicken the hover outline in BaseCampBuilder
(Builder subtask: done by Claude Code directly.)

- Subtask 1: AddSection in BaseCampBuilder now uses ImportAseprite/LoadClips/LoadSprite (not LoadFeet, which would flip the importer back to static) and builds Assets/Animation/Camp/<Name>.controller (default state idle) put on Visual.
- Outline is an inactive parent with four OutlineCopy children offset 2 px (0.0625 units), each with the same controller so hover follows the animation; rejected a larger localScale because it gives uneven thickness. SectionHover is unchanged.
- The scene only builds if missing: delete Assets/Scenes/BaseCamp.unity so the builder recreates it.
- Fix: controllers were only made inside AddSection, which never runs when BaseCamp.unity already exists. Build() now calls EnsureSectionController for the four sections before BuildSceneIfMissing, so the controllers are created either way.
