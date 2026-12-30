using UnityEngine;

namespace LivingCity {
    [CreateAssetMenu(menuName="Chennai/District delivery")]
    public sealed class DistrictContent:ScriptableObject {
        public string jobId,area,resident,pickup,destination,goods,colour;
        public int price,goodwill;
        public bool Valid=>!string.IsNullOrEmpty(jobId)&&!string.IsNullOrEmpty(area)&&!string.IsNullOrEmpty(resident)
            &&!string.IsNullOrEmpty(pickup)&&!string.IsNullOrEmpty(destination)&&pickup!=destination
            &&price>0&&goodwill>0&&!string.IsNullOrEmpty(goods);
    }
}
