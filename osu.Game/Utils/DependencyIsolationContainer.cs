// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;

namespace osu.Game.Utils
{
    /// <summary>
    /// Suppresses dependency resolution to a set of selected types.
    /// Use this to prevent components from resolving dependencies via DI that they should have no access to.
    /// </summary>
    /// <remarks>
    /// One particularly useful usage pattern is suppressing the scope of available components in skinnable containers,
    /// as skinnables use failure to resolve a component as the indication that the component shouldn't be displayed
    /// in the toolbox for a given skinnable container.
    /// </remarks>
    public class DependencyIsolationContainer : IReadOnlyDependencyContainer
    {
        /// <summary>
        /// The list of types which are disallowed to be looked up via this <see cref="DependencyIsolationContainer"/>.
        /// </summary>
        public required Type[] BlockedTypes { get; init; }

        private readonly IReadOnlyDependencyContainer parentDependencies;

        public DependencyIsolationContainer(IReadOnlyDependencyContainer parentDependencies)
        {
            this.parentDependencies = parentDependencies;
        }

        public object? Get(Type type)
        {
            if (BlockedTypes.Contains(type))
                return null;

            return parentDependencies.Get(type);
        }

        public object? Get(Type type, CacheInfo info)
        {
            if (BlockedTypes.Contains(type))
                return null;

            return parentDependencies.Get(type, info);
        }

        public void Inject<T>(T instance) where T : class, IDependencyInjectionCandidate
        {
            parentDependencies.Inject(instance);
        }
    }
}
