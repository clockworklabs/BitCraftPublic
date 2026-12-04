using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public class FloatTest : MonoBehaviour
    {
        void Start()
        {
            for (int x = 0; x < 10; x++)
            {
                for (int z = 0; z < 10; z++)
                {
                    FloatHexTile f = new FloatHexTile(x, z, 0);
                    var coord = f.ToCenterPositionVector2();
                    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.transform.position = new Vector3(coord.x, 0, coord.y);
                    go.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
                    go.name = $"Float {x},{z}";
                    if (x == 0 || z == 0)
                        go.GetComponent<MeshRenderer>().material.color = Color.red;
                }
            }

            for (int x = 0; x < 5; x++)
            {
                for (int z = 0; z < 5; z++)
                {
                    SmallHexTile f = new SmallHexTile(new OffsetCoordinates(x, z, 0));
                    var coord = f.ToCenterPositionVector2();
                    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.position = new Vector3(coord.x, 0, coord.y);
                    go.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
                    go.name = $"Small {x},{z}";
                    if (x == 0 || z == 0)
                        go.GetComponent<MeshRenderer>().material.color = Color.blue;
                }
            }

            SmallHexTile s2 = new SmallHexTile(new OffsetCoordinates(0, 0, 0));
            var f2 = new FloatHexTile(s2);
            var coord2 = f2.ToCenterPositionVector2();
            GameObject go2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go2.transform.position = new Vector3(coord2.x, 1, coord2.y);
            go2.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            go2.GetComponent<MeshRenderer>().material.color = Color.yellow;


            raycastObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            raycastObj.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            raycastObj.GetComponent<MeshRenderer>().material.color = Color.green;
            GameObject.Destroy(raycastObj.GetComponent<BoxCollider>());

            raycastSmallObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            raycastSmallObj.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            raycastSmallObj.GetComponent<MeshRenderer>().material.color = Color.yellow;
            GameObject.Destroy(raycastSmallObj.GetComponent<BoxCollider>());

            raycastFloat2Obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            raycastFloat2Obj.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            raycastFloat2Obj.GetComponent<MeshRenderer>().material.color = Color.cyan;
            GameObject.Destroy(raycastFloat2Obj.GetComponent<BoxCollider>());
        }

        GameObject raycastObj;
        GameObject raycastSmallObj;
        GameObject raycastFloat2Obj;
        GameObject prevObj;
        Color prevColor;
        void Update()
        {
            //if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out var hit))
            //{
            //    if (prevObj != null)
            //        prevObj.GetComponent<MeshRenderer>().material.color = prevColor;
            //    prevObj = hit.collider.gameObject;
            //    if (prevObj.name.StartsWith("Float"))
            //    {
            //        prevObj.GetComponent<MeshRenderer>().material.color = prevColor;
            //    }
            //}

            if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out var hit))
            {
                var p = hit.point;
                var f = FloatHexTile.FromPosition(p, 0);
                raycastObj.transform.position = f.ToCenterPosition();
                raycastSmallObj.transform.position = f.ParentSmallTile.ToCenterPosition() + Vector3.up;
                Debug.LogError(f.ToString());
            }
        }
    }
}