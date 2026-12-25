using UnityEngine;
using System.Runtime.InteropServices;

public class SpectranceController : MonoBehaviour
{
    [Header("GPU Settings")]
    public ComputeShader computeShader;
    public Material particleMaterial;
    public Mesh sphereMesh;
    public int particleCount = 12000;
    public float particleSize = 0.018f;

    [Header("Meta Quest Hands (OVRHand)")]
    public Transform leftHandAnchor;
    public Transform rightHandAnchor;
    public float attractStrength = 12f;
    public float repelStrength = -18f;

    private ComputeBuffer particleBuffer;
    private int kernelIndex;

    struct Particle
    {
        public Vector3 position;
        public Vector3 velocity;
        public Vector4 color;
    }

    void Start()
    {
        kernelIndex = computeShader.FindKernel("CSMain");
        particleBuffer = new ComputeBuffer(particleCount, Marshal.SizeOf(typeof(Particle)));

        Particle[] initData = new Particle[particleCount];
        for (int i = 0; i < particleCount; i++)
        {
            initData[i] = new Particle
            {
                position = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.5f, 2.0f), Random.Range(0.6f, 2.2f)),
                velocity = Random.insideUnitSphere * 0.2f,
                color = Random.ColorHSV(0f, 1f, 0.8f, 1f, 1f, 1f)
            };
        }
        particleBuffer.SetData(initData);
        particleMaterial.SetBuffer("_Particles", particleBuffer);
    }

    void Update()
    {
        float leftForce = GetHandForce(true);
        float rightForce = GetHandForce(false);

        computeShader.SetBuffer(kernelIndex, "particles", particleBuffer);
        computeShader.SetInt("particleCount", particleCount);
        computeShader.SetFloat("deltaTime", Time.deltaTime);
        computeShader.SetVector("leftHandPos", leftHandAnchor ? leftHandAnchor.position : Vector3.one * 99f);
        computeShader.SetVector("rightHandPos", rightHandAnchor ? rightHandAnchor.position : Vector3.one * 99f);
        computeShader.SetFloat("leftForce", leftForce);
        computeShader.SetFloat("rightForce", rightForce);
        computeShader.SetVector("boundsSize", new Vector3(1.8f, 2.5f, 2.8f));

        int threadGroups = Mathf.CeilToInt(particleCount / 256f);
        computeShader.Dispatch(kernelIndex, threadGroups, 1, 1);

        particleMaterial.SetFloat("_ParticleSize", particleSize);
        Graphics.DrawMeshInstancedProcedural(sphereMesh, 0, particleMaterial, new Bounds(Vector3.zero, Vector3.one * 10f), particleCount);
    }

    float GetHandForce(bool isLeft)
    {
        OVRInput.Controller ctrl = isLeft ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        float grip = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, ctrl);
        float trigger = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, ctrl);

        if (grip > 0.5f) return attractStrength;
        if (trigger > 0.5f) return repelStrength;
        return 3.0f;
    }

    void OnDestroy()
    {
        if (particleBuffer != null) particleBuffer.Release();
    }
}
