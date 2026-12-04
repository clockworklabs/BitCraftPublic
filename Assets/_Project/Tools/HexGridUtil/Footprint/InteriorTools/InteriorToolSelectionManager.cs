using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using SpacetimeDB.BSATN;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace HexGridUtil
{
    public class InteriorToolSelectionManager : MonoBehaviour
    {
        private C5.HashSet<HexCoordinates> _selectedPositions = new();
        private HexCoordinates _selectedPositionOffset = new HexCoordinates();

        private Material _lineMaterial;
        public Color SelectionColor = Color.green;
        public Color MovementColor = Color.cyan;
        public Color PlacementColor = Color.yellow;

        public float SelectionCircleRadius = 9;
        public int SelectionCircleSegments = 20;
        public float SelectionCircleVerticalOffset = .5f;

        public System.Action<List<(HexCoordinates, HexCoordinates)>> OnMoveSelectedPositions;

        public TMP_Text TipText;
        public GameObject TipContainer;

        private enum SelectionState
        {
            Select = 1,
            Move = 2,
        }

        private SelectionState _selectionState;
        private HexCoordinates _mousePositionGrid;
        private HexCoordinates _mousePositionMovementOrigin;

        void OnEnable()
        {
            InputHandler.OnMouseMovementOnGrid += OnMouseMoveOnGrid;
            SetSelectionState(SelectionState.Select);

            CreateLineMaterial();
            RenderPipelineManager.endCameraRendering += DrawLines;
        }

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= DrawLines;
        }

        public void SelectPosition(HexCoordinates position, bool append, bool individualRemoval)
        {
            switch (_selectionState)
            {
                case SelectionState.Move:
                    {
                        var movedPositions = new List<(HexCoordinates, HexCoordinates)>();
                        var movementDelta = _mousePositionGrid - _mousePositionMovementOrigin;

                        foreach (var selectedPosition in _selectedPositions)
                        {
                            movedPositions.Add((selectedPosition, selectedPosition + movementDelta));
                        }

                        OnMoveSelectedPositions?.Invoke(movedPositions);
                        SetSelectionState(SelectionState.Select);

                        //clear selection
                        ClearSelection();
                        break;
                    }
                case SelectionState.Select:
                    {
                        //remove
                        if (_selectedPositions.Contains(position) &&
                            !append)
                        {
                            if (individualRemoval)
                            {
                                _selectedPositions.Remove(position);
                            }
                            else
                            {
                                _selectedPositions.Clear();
                            }
                        }
                        else
                        {
                            //clear first
                            if (!append &&
                                !individualRemoval)
                            {
                                _selectedPositions.Clear();
                            }

                            _selectedPositions.Add(position);
                        }

                        break;
                    }
            }
        }

        private void SetSelectionState(SelectionState selectState)
        {
            _selectionState = selectState;
        }

        public void IncrementSelectionState()
        {
            _selectionState++;
            if (_selectionState > SelectionState.Move)
            {
                _selectionState = SelectionState.Select;
            }

            if (_selectionState == SelectionState.Move)
            {
                _mousePositionMovementOrigin = _mousePositionGrid;
            }
        }

        private void OnMouseMoveOnGrid(HexCoordinates position)
        {
            _mousePositionGrid = position;
        }

        private void ClearSelection()
        {
            _selectedPositions.Clear();
        }

        private void DrawLines(ScriptableRenderContext arg1, Camera arg2)
        {
            _lineMaterial.SetPass(0);
            GL.Begin(GL.LINES);

            var movementDelta = _mousePositionGrid - _mousePositionMovementOrigin;

            foreach (var selectedPosition in _selectedPositions)
            {
                GL.Color(SelectionColor);
                DrawCircle(selectedPosition.ToCenterPosition(), SelectionCircleRadius, Vector3.up);

                if (_selectionState == SelectionState.Move)
                {
                    var selectionCenter = selectedPosition.ToCenterPosition();
                    var placementPosition = (selectedPosition + movementDelta).ToCenterPosition();

                    selectionCenter.y += SelectionCircleVerticalOffset;
                    placementPosition.y += SelectionCircleVerticalOffset * 2;

                    GL.Color(MovementColor);
                    GL.Vertex(selectionCenter);
                    GL.Vertex(placementPosition);

                    GL.Color(PlacementColor);
                    DrawCircle(placementPosition, SelectionCircleRadius, Vector3.up);
                }
            }

            GL.End();
        }

        private void DrawCircle(Vector3 position, float radius, Vector3 up)
        {
            Vector3 normal;
            if (Vector3.Cross(up, Vector3.up) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.up).normalized;
            }
            else if (Vector3.Cross(up, Vector3.right) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.right).normalized;
            }
            else if (Vector3.Cross(up, Vector3.forward) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.forward).normalized;
            }
            else
            {
                throw new ArgumentException("up vector can't be the zero vector");
            }

            var offset = normal * radius;
            offset.y += SelectionCircleVerticalOffset;

            var selectionCircleSegmentsFloat = (float)SelectionCircleSegments;
            for (var i = 0; i < selectionCircleSegmentsFloat; i++)
            {
                var q0 = Quaternion.AngleAxis(360 * (i / selectionCircleSegmentsFloat), up);
                var q1 = Quaternion.AngleAxis(360 * ((i + 1) / selectionCircleSegmentsFloat), up);

                var a = position + q0 * offset;
                var b = position + q1 * offset;

                GL.Vertex(a);
                GL.Vertex(b);
            }
        }

        private void CreateLineMaterial()
        {
            if (_lineMaterial) return;
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            _lineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            // Turn on alpha blending
            _lineMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _lineMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            // Turn backface culling off
            _lineMaterial.SetInt("_Cull", (int)CullMode.Off);
            // Turn off depth writes
            _lineMaterial.SetInt("_ZWrite", 0);
        }

        public string GetTooltipText()
        {
            if (_selectedPositions.Count == 0) return string.Empty;
            return _selectionState switch
            {
                SelectionState.Select => "Spacebar to Start Move \n Shift-Click to Append \n Ctrl-Click to Toggle Selection",
                SelectionState.Move => "Left-Click to Confirm Move \n Spacebar to Switch to Select \n Esc to Cancel",
                _ => string.Empty
            };
        }

        public void Reset()
        {
            SetSelectionState(SelectionState.Select);
            ClearSelection();
        }
    }
}