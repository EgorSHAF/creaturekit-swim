using System;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;
using CreatureKit.Swim.Editor;

namespace CreatureKit.Swim.Tests
{
    public class SwimTests
    {
        SwimRig rig;
        Transform mid;
        static Transform Child(Transform parent, float distance)
        {
            Transform child = new GameObject("pivot").transform;
            child.SetParent(parent, false);
            child.localPosition = Vector3.back * distance;
            return child;
        }

        [SetUp]
        public void Build()
        {
            rig = new GameObject("Rig").AddComponent<SwimRig>();
            rig.first = Child(rig.transform, 0);
            mid = Child(rig.first, .2f);
            rig.tip = Child(mid, .8f);
        }

        [TearDown]
        public void Cleanup() => UnityEngine.Object.DestroyImmediate(rig.gameObject);

        [Test] public void FindsPathAcrossBranches()
        {
            Child(rig.first, .4f);
            Assert.IsTrue(RigTools.FromTip(rig.transform, rig.tip, out var first));
            Assert.AreSame(rig.first, first);
            Assert.IsTrue(SwimRig.TryTrace(rig.transform, first, rig.tip, out var path, out _));
            CollectionAssert.AreEqual(new[] { rig.first, mid, rig.tip }, path);
        }

        [Test] public void RejectsWrongBranch()
        {
            rig.tip = Child(rig.transform, .2f);
            Assert.IsFalse(rig.Bind(out _));
        }

        [Test] public void RejectsScale()
        {
            mid.localScale = new Vector3(1,2,1);
            Assert.IsFalse(rig.Validate(out _));
        }

        [Test] public void RejectsParallelAxis()
        {
            rig.bendAxis = Vector3.forward;
            Assert.IsFalse(rig.Validate(out _));
        }

        [Test] public void RejectsCoincidentBones()
        {
            mid.localPosition = Vector3.zero;
            Assert.IsFalse(rig.Bind(out _));
        }

        [Test] public void RejectsIncompleteRig()
        {
            rig.tip = null;
            Assert.IsFalse(rig.Bind(out _));
        }

        [Test] public void RestoresRotatedPose()
        {
            mid.localRotation = Quaternion.Euler(12, 14, 23);
            var initial = mid.localRotation;
            Assert.IsTrue(rig.Bind(out _));
            for (int i=0;i<80;i++) rig.Evaluate(.016f, 1, 120);
            Assert.Greater(Quaternion.Angle(initial, mid.localRotation), .1f);
            Assert.AreEqual(.8f, Vector3.Distance(mid.position, rig.tip.position), .00001f);
            rig.Restore();
            Assert.Less(Quaternion.Angle(initial,mid.localRotation), .05f);
        }

        [Test] public void UsesDistanceInsteadOfIndex()
        {
            rig.settings.tailDegrees = 0;
            Assert.IsTrue(rig.Bind(out _));
            for(int i=0;i<100;i++) rig.Evaluate(.02f, 0, 100);
            float first = Quaternion.Angle(Quaternion.identity, rig.first.rotation);
            float last = Quaternion.Angle(Quaternion.identity, mid.rotation);
            Assert.AreEqual(28f,last,.1f);
            Assert.AreEqual(.04f,first / last,.001f);
        }

        [Test] public void RebindingDoesNotAccumulateOffsets()
        {
            for(int i=0;i<60;i++)
            {
                Assert.IsTrue(rig.Bind(out _));
                rig.Evaluate(.05f,1,100);
            }
            rig.Restore();
            Assert.AreEqual(Vector3.back,rig.tip.position);
        }

        [Test] public void InvalidInputDoesNotPoisonPhase()
        {
            var s = new SwimSolver();
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Step(rig.settings,.01f,float.NaN,0));
            Assert.AreEqual(0,s.Phase);
        }

        [Test] public void MatchesAcrossFrameRates()
        {
            float Run(int hz)
            {
                var s = new SwimSolver();
                for(int i=0;i<3*hz;i++) s.Step(rig.settings,1f/hz,.81f,56);
                return s.Angle(rig.settings,1);
            }
            Assert.AreEqual(Run(60),Run(144),.01f);
        }

        [Test] public void RejectsNonFinitePhase()
        {
            rig.phaseOffset = float.NaN;
            Assert.IsFalse(rig.Bind(out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SwimSolver().Reset(float.PositiveInfinity));
        }

        [Test] public void RootTurnLagsAndSettles()
        {
            rig.settings.tailDegrees = 0;
            Assert.IsTrue(rig.Bind(out _));
            for (int i=1;i<=30;i++)
            {
                rig.transform.rotation = Quaternion.Euler(0, i*2, 0);
                rig.UpdateFromRoot(1f/60);
            }
            Assert.Less(Mathf.DeltaAngle(60,mid.eulerAngles.y),-10);
            for (int i=0;i<200;i++) rig.UpdateFromRoot(1f/60);
            Assert.AreEqual(0,Mathf.DeltaAngle(60,mid.eulerAngles.y),.05f);
        }

        [Test] public void TeleportClearsTurn()
        {
            rig.settings.tailDegrees = 0;
            Assert.IsTrue(rig.Bind(out _));
            rig.transform.rotation = Quaternion.Euler(0,35,0);
            rig.UpdateFromRoot(.05f);
            rig.transform.position = Vector3.right * 5;
            rig.UpdateFromRoot(.05f);
            Assert.AreEqual(0,Mathf.DeltaAngle(35,mid.eulerAngles.y),.05f);
        }

        [Test] public void StationaryChainKeepsFinitePose()
        {
            Assert.IsTrue(rig.Bind(out _));
            rig.UpdateFromRoot(.01f);
            Assert.IsFalse(float.IsNaN(rig.tip.position.x));
        }

        [Test] public void LateralDisplacementLeavesAWake()
        {
            rig.settings.tailDegrees = 0;
            rig.stroke = Stroke.WholeBody;
            Assert.IsTrue(rig.Bind(out _));
            rig.transform.position = Vector3.right * .12f;
            rig.Evaluate(.04f, 1, 0);
            Assert.Less(rig.tip.position.x, .08f);
            Assert.AreEqual(.8f, Vector3.Distance(mid.position, rig.tip.position), .00001f);
            for (int i = 0; i < 250; i++) rig.Evaluate(.02f, 0, 0);
            Assert.AreEqual(.12f, rig.tip.position.x, .001f);
        }

        [Test] public void PitchAndRollPreserveRootAndLengths()
        {
            rig.stroke = Stroke.TailDriven;
            Assert.IsTrue(rig.Bind(out _));
            for (int i = 1; i < 90; ++i)
            {
                var target = Quaternion.Euler(i * .6f, i, i * .3f);
                rig.transform.rotation = target;
                rig.UpdateFromRoot(.016f);
                Assert.Less(Quaternion.Angle(target,rig.transform.rotation),.08f);
                Assert.AreEqual(.2f, Vector3.Distance(rig.first.position,mid.position), .00001f);
                Assert.AreEqual(.8f, Vector3.Distance(mid.position,rig.tip.position),.00001f);
            }
        }

        [Test] public void SteeringReversesAndTeleportResets()
        {
            rig.stroke = Stroke.WholeBody;
            rig.settings.tailDegrees = 0;
            Assert.IsTrue(rig.Bind(out _));
            for (int i = 0; i < 90; i++) rig.Evaluate(.02f,0,85);
            Assert.Greater(rig.tip.position.x,.2f);
            for (int i = 0; i < 120; i++) rig.Evaluate(.02f,0,-85);
            Assert.Less(rig.tip.position.x,-.2f);
            rig.transform.position = Vector3.up * 10;
            rig.UpdateFromRoot(.02f);
            Assert.AreEqual(0,rig.tip.position.x,.001f);
        }

        [Test] public void FinsMoveAndRestore()
        {
            var fin = Child(mid,.08f);
            fin.localRotation = Quaternion.Euler(12,6,0);
            var baseline = fin.localRotation;
            rig.fins = new[] { new Fin {bone=fin,axis=Vector3.forward,degrees=14,delay=.25f} };
            rig.stroke = Stroke.WholeBody;
            Assert.IsTrue(rig.Bind(out _));
            rig.Evaluate(.02f,.2f,0);
            Assert.Greater(Quaternion.Angle(fin.localRotation,baseline), 5);
            rig.Restore();
            Assert.Less(Quaternion.Angle(fin.localRotation,baseline), .05f);
        }

        [Test] public void RejectsDuplicateAndSpineFinTargets()
        {
            var fin = new Fin {bone=mid,axis=Vector3.forward};
            rig.fins = new[] {fin};
            Assert.IsFalse(rig.Bind(out _));
            fin.bone = Child(mid,1);
            rig.fins = new[] {fin,fin};
            Assert.IsFalse(rig.Bind(out _));
        }

        [Test] public void MovingTurnAgreesAt60And144Hz()
        {
            rig.stroke = Stroke.WholeBody;
            Vector3 Run(int hz)
            {
                rig.Restore();
                rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Assert.IsTrue(rig.Bind(out _));
                for (int i = 1; i <= 2 * hz; i++)
                {
                    float t = (float)i / hz;
                    rig.transform.position = new Vector3(.3f * Mathf.Sin(t*3),0,t*.7f);
                    rig.transform.rotation = Quaternion.Euler(0, 30 * Mathf.Cos(t * 3) - 30, 0);
                    rig.UpdateFromRoot(1f / hz);
                }
                return rig.tip.position;
            }
            Assert.Less(Vector3.Distance(Run(60),Run(144)), .025f);
        }

        [Test] public void PrefabKeepsReferencesAndRefusesOverwrite()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/SwimTest.prefab");
            try
            {
                var prefab = RigTools.SaveFresh(rig, path);
                Assert.IsTrue(prefab.GetComponent<SwimRig>().Validate(out _));
                Assert.IsNull(RigTools.SaveFresh(rig, path));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
