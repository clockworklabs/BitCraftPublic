# VendorContent

BitCraft-authored assets that depend on a third-party (Asset Store) package: materials using a
vendor shader, prefabs using vendor components, and GPU Instancer prototype settings. They used to
live inside the vendor folders; they were moved here (GUIDs unchanged) so the vendor folders contain
only vendor files and can be excluded from the public repository as a whole.

Each subfolder is named after the package it needs. Without that package these assets load but
render with missing shaders or have missing scripts; with it they work as before.

Modified copies of vendor files (for example shader variants) are not kept here; they are stored
as patches under Tools/VendorPatches.

Note: GPU Instancer still creates *new* prototype assets under Assets/GPUInstancer/PrototypeData/Prefab.
Move new ones here so they are not lost with the vendor folder.
