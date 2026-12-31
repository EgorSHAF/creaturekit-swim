using System.Collections.Generic;
using UnityEngine;
using CreatureKit.Swim;

namespace CreatureKit.Examples
{
    // Self-contained sample. The generated mesh and all bones belong to this scene.
    public sealed class ReefLab : MonoBehaviour
    {
        public Shader shader;
        public bool compare;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<SwimRig> swimmers = new List<SwimRig>();
        Material material;
        float time;

        void Start() => Create();
        void Update() => Advance(Time.deltaTime);

        public void Create()
        {
            if (material) return;
            material = new Material(shader);
            Spawn(false, compare ? .86f : 0);
            if (compare) Spawn(true, -.86f);
        }

        public void Advance(float dt)
        {
            time += dt;
            for (int i=0; i<swimmers.Count; i++)
            {
                var rig = swimmers[i];
                float t = time * Mathf.PI + i * 1.8f;
                float angle = 13 * Mathf.Sin(t);
                rig.transform.localRotation = Quaternion.Euler(0, angle, Mathf.Cos(t) * 2);
                // The fish are swimming against a current. Their speed is water-relative.
                rig.Evaluate(dt, rig.Length * .85f, 13 * Mathf.PI * Mathf.Cos(t));
            }
        }

        void Spawn(bool slender, float height)
        {
            var obj = new GameObject(slender ? "Ribbon" : "Dart");
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition = Vector3.up * height;
            int count = slender ? 19 : 10;
            var bones = new Transform[count];
            var bind = new Matrix4x4[count];
            for (int i=0; i<count; i++)
            {
                bones[i] = new GameObject("Joint " + i).transform;
                bones[i].SetParent(i == 0 ? obj.transform : bones[i - 1], false);
                bones[i].localPosition = Vector3.right * (i == 0 ? 2.45f : -4.9f/(count-1));
                bind[i] = bones[i].worldToLocalMatrix * obj.transform.localToWorldMatrix;
            }
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var weights = new List<BoneWeight>();
            Color ink = new Color(.035f,.09f,.18f);
            Color light = new Color(1,.92f,.69f);
            Color baseColor = slender ? new Color(.91f,.31f,.16f) : new Color(.03f,.64f,.68f);
            void Point(Vector3 point, Color color)
            {
                var sample = Mathf.Clamp01((2.45f-point.x)/4.9f)*(count-1);
                int joint = Mathf.Min(count-2, (int)sample);
                float blend = sample - joint;
                weights.Add(new BoneWeight{boneIndex0=joint,boneIndex1=joint+1,weight0=1-blend,weight1=blend});
                verts.Add(point);
                colors.Add(color);
            }
            void Grid(int rows, int cols, System.Action<float,float> vertex)
            {
                for (int i=0;i<=rows;i++)
                for (int j=0;j<=cols;j++)
                {
                    int k=verts.Count;
                    vertex((float)i/rows,(float)j/cols);
                    if (i*j>0) triangles.AddRange(new[]{k-cols-2,k-1,k,k-cols-2,k,k-cols-1});
                }
            }
            float thickness = slender ? .27f : .52f;
            float Radius(float s) => thickness * Mathf.Sqrt(Mathf.Clamp01(1-Mathf.Pow((s-.46f)/.46f,2)))
                * Mathf.Lerp(1.43f,.25f,s) + .069f*s;
            Grid(80,24,(s,q)=>{
                s*=.883f;
                float a=q*Mathf.PI*2;
                float y=Mathf.Sin(a);
                float z=Mathf.Cos(a);
                float r=Radius(s);
                float band=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.15f,Mathf.Abs(y-.09f*Mathf.Sin(7*s))));
                Color color=Color.Lerp(baseColor,ink,Mathf.Clamp01(y*.82f+.15f));
                if (y<0) color=Color.Lerp(color,light,Mathf.Clamp01(-y*1.35f));
                if (s>.15f && s<.82f) color=Color.Lerp(color,light,(1-band)*Mathf.SmoothStep(0,1,Mathf.Min(s-.15f,.82f-s)*15));
                if (y>.15f && s>.18f) color*=1-.32f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(56*s+2*y)),6);
                Point(new Vector3(2.45f-4.9f*s,r*y,.71f*r*z),color);
            });
            Grid(18,16,(s,q)=>{
                float y=2*q-1;
                float length=.46f+.47f*y*y;
                Point(new Vector3(-1.59f-s*length,y*(.15f+s*.49f),0),
                    Color.Lerp(baseColor,light,Mathf.Pow(s,5)));
            });
            Grid(16,6,(s,q)=>Point(new Vector3(.94f-s*1.1f-q*.32f,
                Radius(.31f+.22f*s)*.8f+q*(slender?.20f:.40f)*Mathf.Sin(Mathf.PI*Mathf.Pow(s,.62f)),0),
                Color.Lerp(baseColor,ink,q*.74f)));
            for(int side=-1;side<=1;side+=2)
            {
                int sign=side;
                Grid(12,5,(s,q)=>Point(new Vector3(1.32f-s*.97f-q*.37f*(1-s),
                    -.07f-s*.33f, sign*(thickness*.52f+s*.5f+.09f*q*Mathf.Sin(s*Mathf.PI))),
                    Color.Lerp(ink,baseColor,q)));
                Grid(12,20,(s,q)=>{
                    float a=s*Mathf.PI,b=q*2*Mathf.PI;
                    float r=slender?.066f:.096f;
                    Point(new Vector3(1.87f+r*Mathf.Sin(a)*Mathf.Cos(b),
                        .055f+r*Mathf.Sin(a)*Mathf.Sin(b),sign*(.69f*Radius(.118f)+r*.45f*Mathf.Cos(a))),
                        s<.38f ? ink : light);
                });
            }
            var mesh = new Mesh{name="Procedural fish"};
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bind;
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            var skin = obj.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMaterial=material;
            skin.sharedMesh=mesh;
            skin.bones=bones;
            skin.rootBone=bones[0];
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*12);
            var rig=obj.AddComponent<SwimRig>();
            rig.automatic=false;
            rig.stroke=slender?Stroke.WholeBody:Stroke.TailDriven;
            rig.first=bones[0];
            rig.tip=bones[count-1];
            rig.settings.tailBias=slender?1.12f:2.9f;
            rig.settings.cyclesAlongBody=slender?1.32f:.76f;
            rig.settings.tailDegrees=slender?46:32;
            rig.settings.beatsPerSecond=1 / (.32f + .68f * .85f);
            rig.phaseOffset=slender?.48f:0;
            if (!rig.Bind(out var error)) throw new System.InvalidOperationException(error);
            swimmers.Add(rig);
        }

        void OnDestroy()
        {
            if (!Application.isPlaying) return;
            foreach (var mesh in meshes) Destroy(mesh);
            if (material) Destroy(material);
        }
    }
}
