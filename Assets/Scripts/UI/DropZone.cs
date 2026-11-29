using System;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Tempat melepas DragSource. Pemiliknya mengatur apa yang terjadi lewat OnDrop.</summary>
    public class DropZone : MonoBehaviour
    {
        /// <summary>Dipanggil saat benda dilepas di sini.</summary>
        public Action<DragSource> OnDrop;

        public void Receive(DragSource source) => OnDrop?.Invoke(source);
    }
}
