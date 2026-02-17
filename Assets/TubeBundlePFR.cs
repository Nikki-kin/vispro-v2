using UnityEngine;
using System.Collections.Generic;

public class TubeBundlePFR : MonoBehaviour
{
    [Header("References")]
    public ParticleSystem gasParticles;
    public Transform tubeBundleRoot;

    [Header("Geometry")]
    public float tubeRadius = 0.01f;
    public float reactorLength = 10f;

    [Header("Flow")]
    public float axialVelocity = 2f;

    [Header("Reaction (Methanation)")]
    public float rateConstant = 0.4f; // pseudo-first-order

    ParticleSystem.Particle[] particles;
    Transform[] tubes;

    // Locks each particle to ONE tube
    Dictionary<uint, Transform> particleTube = new();

    void Start()
    {
        tubes = tubeBundleRoot.GetComponentsInChildren<Transform>();
    }

    void LateUpdate()
    {
        int count = gasParticles.particleCount;
        if (particles == null || particles.Length < count)
            particles = new ParticleSystem.Particle[count];

        gasParticles.GetParticles(particles);

        for (int i = 0; i < count; i++)
        {
            uint id = particles[i].randomSeed;

            // STEP 1: Assign tube once (inlet boundary condition)
            if (!particleTube.ContainsKey(id))
            {
                Transform tube = tubes[Random.Range(1, tubes.Length)];
                particleTube[id] = tube;

                Vector2 r = Random.insideUnitCircle * tubeRadius;
                particles[i].position = tube.TransformPoint(
                    new Vector3(r.x, r.y, 0)
                );
            }

            Transform t = particleTube[id];

            // STEP 2: Plug flow motion (axial only)
            Vector3 pos = particles[i].position;
            pos += t.forward * axialVelocity * Time.deltaTime;

            // STEP 3: Axial coordinate (0 → L)
            float z = Vector3.Dot(pos - t.position, t.forward);
            float zNorm = Mathf.Clamp01(z / reactorLength);

            // STEP 4: PFR conversion model
            float X = 1f - Mathf.Exp(-rateConstant * zNorm * reactorLength);

            // STEP 5: Reaction visualization
            particles[i].startColor = Color.Lerp(
                Color.cyan,           // H2 + CO2
                new Color(1f, 0.5f, 0f), // CH4
                X
            );

            particles[i].startSize = 0.015f + X * 0.01f;

            // STEP 6: Outlet boundary condition
            if (z > reactorLength)
            {
                particles[i].remainingLifetime = 0;
                particleTube.Remove(id);
            }
            else
            {
                particles[i].position = pos;
            }
        }

        gasParticles.SetParticles(particles, count);
    }
}
