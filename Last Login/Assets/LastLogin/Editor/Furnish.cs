using UnityEngine;

namespace LastLogin.Build
{
    /// Furniture and props, room by room (see Props*.cs).
    public static partial class Furnish
    {
        public static void Build(Transform root)
        {
            var g = Builder.Group("Furniture & props", root);
            Ground(g);
            Upper(g);
            Basement(g);
            RouteB(g);   // Route B: Dad's workshop and what he kept there
        }
    }
}
