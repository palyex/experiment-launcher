using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Objet du décor qui montre l'électricité ou la chaleur du local. Il lit la partie, il ne décide de rien.</summary>
    public abstract class EnergyView : MonoBehaviour
    {
        public abstract void Bind(SpaceContext context);
    }
}
