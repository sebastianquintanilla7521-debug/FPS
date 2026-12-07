using UnityEngine;
using UnityEditor;
using System;
public static class VerifyRoof {
 public static void Run() {
  var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Peel Motel Roof.anim");
  var root=new GameObject("Motel Roof Giant");
  var actor=new GameObject("Giant Rig").transform; actor.SetParent(root.transform);
  var motion=new GameObject("Reveal Motion").transform; motion.SetParent(actor);
  var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MotelGiant.fbx"),motion);
  model.name="MotelGiant";
  var hinge=new GameObject("Roof Hinge").transform;hinge.SetParent(root.transform);
  foreach(var b in AnimationUtility.GetCurveBindings(clip))if(!root.transform.Find(b.path))throw new Exception("Missing animation path "+b.path);
  clip.SampleAnimation(root,3.7f);
  var wrist=model.transform.Find("Chest/RightShoulder/RightElbow/RightWrist");
  Debug.Log("GIANT_PROOF "+clip.length+" hinge "+hinge.localEulerAngles+" wrist "+wrist.position+" aim "+model.transform.Find("Chest/Head/ScreenCenter").position);
  if(Quaternion.Angle(hinge.localRotation,Quaternion.Euler(76,0,0))>1)throw new Exception("Hinge did not open");
 }
}
