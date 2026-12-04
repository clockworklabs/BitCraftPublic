using System.Collections.Generic;
using System.Linq;
using BitCraft.IconsTool;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class RigidbodyVfx : MonoBehaviour, IVfxAliveIndicator
    {
        [System.Serializable]
        public class Body
        {
            public GameObject gameObject;
            public string Name => gameObject ? gameObject.name : "Body";

            public bool customCenterOfMass;

            [InlineButton(nameof(DetectCoM), icon: SdfIconType.Search, label: "Detect"), ShowIf(nameof(customCenterOfMass))]
            public Vector3 centerOfMass;

            [SerializeField, ShowIf(nameof(customCenterOfMass)), LabelText("Draw CoM")]
            public bool drawCoM;
            
            public Rigidbody Rigidbody { get; set; }
            
            public Vector3 OriginalLocalPos { get; set; }
            public Quaternion OriginalLocalRot { get; set; }
            
            public void DetectCoM()
            {
                if (!gameObject)
                    return;
                
                var meshFilter = gameObject.GetComponent<MeshFilter>();
                if (!meshFilter)
                    return;

                var verts = meshFilter.sharedMesh.vertices;
                Vector3 sum = Vector3.zero;
                foreach (var vert in verts)
                {
                    sum += vert;
                }

                centerOfMass = sum / verts.Length;
            }
        }

        [SerializeField, ListDrawerSettings(ListElementLabelName = "Name"), InlineButton(nameof(DetectBodies), SdfIconType.Search, "" )]
        private List<Body> bodies;

        [SerializeField]
        private bool applyForceOnEnable;

        [SerializeField, ShowIf(nameof(applyForceOnEnable)), MinMaxSlider(-10, 10, true)]
        private Vector2 yForce;

        [SerializeField, ShowIf(nameof(applyForceOnEnable)),MinMaxSlider(-10, 10, true)]
        private Vector2 xForce;

        [SerializeField, ShowIf(nameof(applyForceOnEnable)),MinMaxSlider(-10, 10, true)]
        private Vector2 zForce;
        
        [SerializeField, ShowIf(nameof(applyForceOnEnable)),MinMaxSlider(-10, 10, true)]
        private Vector2 radialForce;
        
        [SerializeField]
        private bool applyRandomTorqueOnEnable;
        
        [SerializeField, ShowIf(nameof(applyRandomTorqueOnEnable)),MinMaxSlider(-10, 10, true)]
        private Vector2 randomTorqueMagnitude;

        [SerializeField]
        private float gravityScale = 2.0f;

        [SerializeField]
        private float lifetime = 5.0f;

        private float _timeEnabled;

        public bool IsAlive => Time.time - _timeEnabled <= lifetime;

        private void Awake()
        {
            if (bodies == null)
                return;
            
            foreach (var body in bodies)
            {
                body.Rigidbody = body.gameObject.GetOrAddComponent<Rigidbody>();
                body.OriginalLocalPos = transform.localPosition;
                body.OriginalLocalRot = transform.localRotation;
                if (body.customCenterOfMass)
                    body.Rigidbody.centerOfMass = body.centerOfMass;
            }
        }

        private void OnEnable()
        {
            _timeEnabled = Time.time;
            
            if (bodies == null)
                return;
            
            foreach (var body in bodies)
            {
                body.Rigidbody.velocity = Vector3.zero;
                body.Rigidbody.angularVelocity = Vector3.zero;
                body.gameObject.transform.localPosition = body.OriginalLocalPos;
                body.gameObject.transform.localRotation = body.OriginalLocalRot;

                if (applyForceOnEnable)
                {
                    float x = Random.Range(xForce.x, xForce.y);
                    float y = Random.Range(yForce.x, yForce.y);
                    float z = Random.Range(zForce.x, zForce.y);
                    var force = new Vector3(x, y, z);

                    var radialDirWorldspace = body.gameObject.transform.TransformDirection(body.Rigidbody.centerOfMass);
                    var radialMagnitude = Random.Range(this.radialForce.x, this.radialForce.y);
                    force += radialDirWorldspace * radialMagnitude;
                    
                    body.Rigidbody.AddForce(force, ForceMode.VelocityChange);
                }

                if (applyRandomTorqueOnEnable)
                {
                    var torqueDir = Random.onUnitSphere;
                    var torqueMag = Random.Range(randomTorqueMagnitude.x, randomTorqueMagnitude.y);
                    body.Rigidbody.AddTorque(torqueDir * torqueMag, ForceMode.VelocityChange);  
                }
            }
        }

        private void FixedUpdate()
        {
            if (bodies == null)
                return;
            
            Vector3 force = Physics.gravity * (gravityScale - 1);
            foreach (var body in bodies)
            {
                body.Rigidbody.AddForce(force);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (bodies == null)
                return;
            
            foreach (var body in bodies)
            {
                if (!body.drawCoM || !body.customCenterOfMass)
                    continue;
                
                Gizmos.color = Color.green;
                Vector3 pos = body.gameObject.transform.TransformPoint(body.centerOfMass);
                Gizmos.DrawSphere(pos, 0.5f);
            }
        }

        private void DetectBodies()
        {
            if (bodies == null)
                bodies = new();
            
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.GetComponent<MeshFilter>())
                {
                    var existing = bodies.FirstOrDefault(b => b.gameObject == child.gameObject);
                    if(existing != null)
                        continue;
                    
                    var body = new Body() { gameObject = child.gameObject, customCenterOfMass = true };
                    body.DetectCoM();
                    bodies.Add(body);
                }
            }
        }
    }
}