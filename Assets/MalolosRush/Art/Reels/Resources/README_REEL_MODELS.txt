Reel-only models.

Each reel has its own copy of its model and its own materials in ReelModels/<reelId>/.
Edit or replace them freely: the in-game prefabs and materials are separate and untouched.
To use a higher-quality model: import it under ReelModels/<reelId>/, make a prefab, and set 'Stage Resource' on
Assets/MalolosRush/UI/Resources/HeritageReels/Reel_<name>.asset to its path (without Assets/.../Resources/ or extension).
Reel models are loaded only while a reel plays and released afterwards.
