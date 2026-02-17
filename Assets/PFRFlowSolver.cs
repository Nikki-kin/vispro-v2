using UnityEngine;

public class PFRFlowSolver : MonoBehaviour
{
    public ParticleSystem gasParticles;

    public float axialVelocity = 0.8f;
    public float reactorLength = 0.3f;
    public float rateConstant = 3.05f;

    ParticleSystem.Particle[] particles;

    void LateUpdate()
    {
        int count = gasParticles.particleCount;
        if (particles == null || particles.Length < count)
            particles = new ParticleSystem.Particle[count];

        gasParticles.GetParticles(particles);

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = particles[i].position;

            pos.x += axialVelocity * Time.deltaTime;
            particles[i].position = pos;

            float x = Mathf.Clamp(pos.x, 0f, reactorLength);
            float X = 1f - Mathf.Exp(-rateConstant * x);

            particles[i].startColor = Color.Lerp(
                Color.cyan,
                new Color(1f, 0.5f, 0f),
                X
            );

            particles[i].startSize = 0.015f + 0.01f * X;
        }

        gasParticles.SetParticles(particles, count);
    }
}
