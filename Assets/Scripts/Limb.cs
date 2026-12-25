using UnityEngine;

namespace Whiskers
{
    // Osso de bicho girado em eixos do corpo (x = lado, y = cima, z = frente), nao nos eixos que o FBX deu pro osso.
    public readonly struct Limb
    {
        readonly Transform bone; readonly Quaternion rest, frame;
        public Limb(Transform body, string name)
        {
            bone = System.Array.Find(body.GetComponentsInChildren<Transform>(true), t => t.name == name);
            rest = bone.localRotation; frame = Quaternion.Inverse(body.rotation) * bone.parent.rotation;
        }
        public Transform Bone => bone;
        public void Turn(Quaternion q) => bone.localRotation = Quaternion.Inverse(frame) * q * frame * rest;
        public void Turn(float pitch, float yaw = 0f, float roll = 0f) => Turn(Quaternion.Euler(pitch, yaw, roll));
    }
}
