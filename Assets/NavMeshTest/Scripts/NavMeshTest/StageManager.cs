using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

namespace NavMeshTest
{
    public class StageManager : MonoBehaviour
    {
        [Header("NavMesh")]
        [SerializeField] private NavMeshSurface navMeshSurface;

        [Header("障害物")]
        [SerializeField] private List<BoxCollider> obstacles = new List<BoxCollider>();

        public List<BoxCollider> GetObstacles()
        {
            return obstacles;
        }

        [ContextMenu("NavMesh更新")]
        public void UpdateNavMesh()
        {
            if (navMeshSurface == null) return;

            navMeshSurface.BuildNavMesh();
        }
    }
}
