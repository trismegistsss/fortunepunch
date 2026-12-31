using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Characters
{
    [CreateAssetMenu(fileName = "CharacterDatabase", menuName = "FortunePunch/Characters/Database")]
    public sealed class CharacterDatabase : ScriptableObject
    {
        public List<CharacterConfig> characters = new();    // порядок = порядок в магазине

        public CharacterConfig Get(string id) => characters.Find(c => c.id == id);
    }
}
