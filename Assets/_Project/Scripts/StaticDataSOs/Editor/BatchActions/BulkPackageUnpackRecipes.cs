#if ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class BulkPackageUnpackRecipes : BatchAction
    {
        public string cargoTagToFind = "Package";
        protected override string Description => "Creates a Crafting Recipe for each package with the inputs and outputs reversed. " +
                                                 "This allows players to bulk unpack packages without needing to manually do it one-by-one via context menu.";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var c in StaticDataCache<Crafting>.Get())
            {
                var isPackageRecipe = c.output is { Count: 1 }
                                      && c.output[0].cargo != null
                                      && c.output[0].cargo.tag == cargoTagToFind;
                if (!isPackageRecipe)
                {
                    continue;
                }

                var inputItem = c.input[0].item;
                var outputCargo = c.output[0].cargo;

                var unpackRecipe = StaticDataCache<Crafting>.Get().FirstOrDefault(c => c.input.Count == 1 &&
                    c.input[0].cargo == outputCargo &&
                    c.output[0].item == inputItem);

                var isNewAsset = unpackRecipe == null;

                if (isNewAsset)
                {
                    unpackRecipe = ScriptableObject.CreateInstance<Crafting>();
                }
                StaticDataHelper.CloneTemplate(c, unpackRecipe);

                unpackRecipe.input = new List<InputStack> { new(outputCargo, c.output[0].quantity, 1) };
                unpackRecipe.output = new List<Stack> { new(inputItem, c.input[0].quantity) };
                unpackRecipe.actionName = "Unpack {1}";
                unpackRecipe.editorDisplayName = $"Unpack {c.DisplayName}";

                if (isNewAsset)
                {
                    unpackRecipe.SaveToFile();
                }
                else
                {
                    EditorUtility.SetDirty(unpackRecipe);
                }

                counter++;
            }

            Debug.Log($"Done processing {counter} items.");

            EditorUtility.DisplayDialog("Done", "Done creating recipes. Remember to hit ctrl + S to save!", "OK");

            AssetDatabase.SaveAssets();
        }
    }
}
#endif