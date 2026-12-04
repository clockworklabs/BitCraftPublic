using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Searcher;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Cheats
{
    internal class EditorLayoutCachedListView<T>
    {
        //Assumes all items are same height

        public Func<List<T>> ItemGetter;
        public Action<T, int> ItemRenderer;

        private Vector2 ScrollPosition;
        private Rect ListRect;

        private float ElementHeightWithPadding = 1f;
        private bool ElementSizeInitialized;
        private int LastItemCount;

        public bool IsInteractable;

        public void OnGUI()
        {
            if (ElementSizeInitialized)
            {
                OnGUI_Initialized();
            }
            else
            {
                OnGUI_Uninitialized();
            }
        }

        public void OnGUI_Initialized()
        {
            //Only render visible elements
            ScrollPosition = EditorGUILayout.BeginScrollView(ScrollPosition);
            var items = ItemGetter();

            if (items.Count != LastItemCount)
            {
                ScrollPosition = Vector2.zero; //Reset scroll when search filter changes
                LastItemCount = items.Count;
            }

            int startElementsToSkip = Mathf.Max(0, (int)(ScrollPosition.y / ElementHeightWithPadding));
            var remainingScroll = ScrollPosition.y - startElementsToSkip * ElementHeightWithPadding;
            int elementsToRender = Mathf.CeilToInt((ListRect.height + remainingScroll) / ElementHeightWithPadding);
            int endElementsToSkip = Mathf.Max(0, items.Count - startElementsToSkip - elementsToRender);

            if (startElementsToSkip > 0)
            {
                //Top spacing
                GUILayoutUtility.GetRect(1, startElementsToSkip * ElementHeightWithPadding);
            }

            GUI.enabled = IsInteractable;
            int lastElementToRender = Mathf.Min(items.Count - 1, startElementsToSkip + elementsToRender);
            for (int i = startElementsToSkip; i <= lastElementToRender; i++)
            {
                try
                {
                    ItemRenderer(items[i], i);
                }
                catch
                {
                    if (endElementsToSkip > 0) //Sometimes GUILayout momentarily freaks out when you scroll to the bottom of the list. That's fine since we're doing some hacky things
                    {
                        throw;
                    }
                    else
                    {
                        Debug.LogError("GUILayout tantrum. Ignore next exception");
                    }
                }
            }
            GUI.enabled = true;

            if (endElementsToSkip > 0)
            {
                //Bottom spacing
                GUILayoutUtility.GetRect(1, endElementsToSkip * ElementHeightWithPadding);
            }

            EditorGUILayout.EndScrollView();
            var r = GUILayoutUtility.GetLastRect();
            if (r.width > 2) //OnGUI is weird
            {
                ListRect = r;
            }
        }

        public void OnGUI_Uninitialized()
        {
            //Render everything until we know element size
            ScrollPosition = EditorGUILayout.BeginScrollView(ScrollPosition);
            var items = ItemGetter();

            int i = 0;
            Rect? firstRect = null;
            Rect? secondRect = null;
            GUI.enabled = IsInteractable;
            foreach (var item in items)
            {
                ItemRenderer(item, i);

                if (i == 0)
                {
                    firstRect = GUILayoutUtility.GetLastRect();
                }
                else if (i == 1)
                {
                    secondRect = GUILayoutUtility.GetLastRect();
                }
                i++;
            }
            GUI.enabled = true;

            if (secondRect.HasValue && firstRect.Value.height > 2) //OnGUI is weird
            {
                var elementHeight = firstRect.Value.height;
                var elementPadding = secondRect.Value.y - firstRect.Value.yMax;
                ElementHeightWithPadding = elementHeight + elementPadding;
                ElementSizeInitialized = true;
            }

            EditorGUILayout.EndScrollView();
            ListRect = GUILayoutUtility.GetLastRect();
        }
    }
}