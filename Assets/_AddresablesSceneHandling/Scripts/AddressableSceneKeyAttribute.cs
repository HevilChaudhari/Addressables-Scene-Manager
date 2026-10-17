using System;
using UnityEngine;

namespace AddresablesSceneHandling
{
    /// <summary>
    /// Attribute to place on string fields to turn them into an Addressable Scene Key dropdown in the Inspector.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public class AddressableSceneKeyAttribute : PropertyAttribute
    {
    }
}
