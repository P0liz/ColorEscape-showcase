using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.UI;


public class TorchRaycasting : MonoBehaviour
{
    public Color[] colors;
    private int colorIndex;
    public float rayDistance = 12f;
    public float spotAngle = 60f;
    public float torchRotationSpeed = 10f;

    private Light torch;
    private float sphereRadius = 1.5f;
    private float maxAngle;
    private GameObject torchButton;

    //Movement
    private StarterAssetsInputs input;
    private Transform torchTransform;

    void Start()
    {
        torch = GetComponent<Light>();
        torch.range = rayDistance;
        torch.spotAngle = spotAngle;

        // Initialize with random color
        colorIndex = Random.Range(0, colors.Length);
        torch.color = colors[colorIndex];

        input = GetComponentInParent<StarterAssetsInputs>();
        torchTransform = GetComponent<Transform>();
        maxAngle = spotAngle / 2f;

        // Sync UI button color with torch color
        torchButton = GameObject.Find("UI_Virtual_Button_Torch");
        torchButton.GetComponent<Image>().color = torch.color;
    }

    void Update()
    {
        if (input != null && input.torchPressed)
        {
            ChangeColor();
            input.torchPressed = false; // Reset to prevent continuous toggle
        }
    }

    void FixedUpdate()
    {
        RaycastFromTorch();
    }


    /// <summary>
    /// Cycles to the next color in the colors array and updates both the torch light and UI button.
    /// </summary>
    public void ChangeColor()
    {
        if (colors.Length == 0 || torch == null)
            return;

        colorIndex = (colorIndex + 1) % colors.Length;
        torch.color = colors[colorIndex];
        torchButton.GetComponent<Image>().color = torch.color;
    }

    /// <summary>
    /// Performs a SphereCast to detect enemies, then validates each hit with:
    /// 1. Wall occlusion check (line-of-sight)
    /// 2. FOV cone angle check
    /// 3. Color matching between torch and enemy material
    /// Enemies that pass all checks are frozen via OnHitByTorch().
    /// </summary>
    private float angle;
    private HashSet<EnemyController> previouslyHitEnemies = new HashSet<EnemyController>();
    void RaycastFromTorch()
    {
        Ray ray = new Ray(transform.position, transform.forward);

        // Broad-phase detection: find all enemies in the torch cone volume
        RaycastHit[] hits = Physics.SphereCastAll(ray.origin, sphereRadius, transform.forward, rayDistance, LayerMask.GetMask("Enemy"));

        HashSet<EnemyController> currentlyHitEnemies = new HashSet<EnemyController>();

        foreach (var hit in hits)
        {
            // Wall line-of-sight check
            Vector3 directionToTarget = (hit.transform.position - transform.position).normalized;
            float distanceToTarget = Vector3.Distance(transform.position, hit.transform.position);
            int wallMask = LayerMask.GetMask("Ignore Raycast");

            if (Physics.Raycast(transform.position, directionToTarget, out RaycastHit wallHit, distanceToTarget, wallMask))
            {
                Debug.DrawLine(transform.position, wallHit.point, Color.red);
                continue;
            }

            float angleToTarget = Vector3.Angle(transform.forward, directionToTarget);
            angle = angleToTarget;

            // Freeze enemy only if within FOV cone and color matches
            if (angleToTarget < maxAngle)
            {
                Renderer rend = hit.collider.GetComponent<Renderer>();
                if (rend != null && rend.material.color == torch.color)
                {
                    EnemyController enemy = hit.collider.GetComponent<EnemyController>();
                    if (enemy != null)
                    {
                        enemy.OnHitByTorch();
                        currentlyHitEnemies.Add(enemy);
                    }
                }
            }
        }

        // Resume movement for enemies that left the torch cone
        foreach (var enemy in previouslyHitEnemies)
        {
            if (!currentlyHitEnemies.Contains(enemy))
            {
                enemy.OnNotHitByTorch();
            }
        }

        previouslyHitEnemies = currentlyHitEnemies;

        if (currentlyHitEnemies.Count == 0)
        {
            Debug.DrawRay(ray.origin, ray.direction * rayDistance, Color.yellow);
        }
    }

#if UNITY_EDITOR    // Debug visualization
    private void OnDrawGizmos()
    {
        if (torchTransform == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(torchTransform.position, sphereRadius);

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, -angle, 0) * transform.forward * rayDistance);
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, angle, 0) * transform.forward * rayDistance);

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, -maxAngle, 0) * transform.forward * rayDistance);
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, maxAngle, 0) * transform.forward * rayDistance);
    }
#endif
}
