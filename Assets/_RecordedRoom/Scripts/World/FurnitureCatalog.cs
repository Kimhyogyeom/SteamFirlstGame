using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.World
{
    /// <summary>집 생성기가 쓰는 모델과 재질 목록. 메뉴 RecordedRoom/Build Main Scene 이 자동으로 채운다.</summary>
    [CreateAssetMenu(menuName = "RecordedRoom/Furniture Catalog")]
    public class FurnitureCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public GameObject prefab;
        }

        public List<Entry> models = new List<Entry>();

        [Header("벽·바닥·천장")]
        public Material wallpaper;
        public Material plaster;
        public Material peeling;
        public Material woodFloor;
        public Material laminate;
        public Material tiles;
        public Material ceiling;
        public Material carpet;
        public Material blackPlanks;
        public Material concrete;
        public Material rubber;

        [Header("기타")]
        public Material trim;
        public Material door;
        public Material counter;
        public Material porcelain;
        public Material appliance;
        public Material glass;
        public Material paper;
        public Texture2D[] posters;

        Dictionary<string, GameObject> lookup;

        public GameObject Get(string id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, GameObject>();
                foreach (var e in models)
                    if (e.prefab) lookup[e.id] = e.prefab;
            }
            return lookup.TryGetValue(id, out var go) ? go : null;
        }
    }
}
