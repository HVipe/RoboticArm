using UnityEngine;

namespace ConveyorSystem
{
    // 标记组件：记录物体上一次所属容器的标签
    public class ContainerStamp : MonoBehaviour
    {
        [Tooltip("上一次所属容器的标签（用于在再次抓取时减少计数）")]
        public string lastContainerTag = string.Empty;
    }
}





