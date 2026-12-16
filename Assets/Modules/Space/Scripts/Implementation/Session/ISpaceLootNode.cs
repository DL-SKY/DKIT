using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// One loot source for a sector visit. <typeparamref name="TSource"/> is the body that was lost.
    /// The list is new on every call. The profile is not written here.
    /// </summary>
    public interface ISpaceLootNode<in TSource>
    {
        List<SpaceCargoStack> Generate(TSource source);
    }
}
