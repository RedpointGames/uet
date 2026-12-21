namespace Redpoint.CloudFramework.Repository
{
    using Google.Cloud.Datastore.V1;
    using Redpoint.CloudFramework.Models;
    using System.Diagnostics.CodeAnalysis;

    public static class RepositoryExtensions
    {
        /// <summary>
        /// Match if the key of the entity has the specified parent key as an ancestor.
        /// </summary>
        /// <param name="key">The key of the entity.</param>
        /// <param name="parent">The parent key to check as the ancestor.</param>
        /// <returns>True if the parent key is an ancestor of the key.</returns>
        public static bool HasAncestor(this UntypedKey key, UntypedKey? parent)
        {
            ArgumentNullException.ThrowIfNull(key);

            var keyParent = key.__InternalDatastoreKey__.GetParent();
            if (keyParent != null)
            {
                return keyParent.Equals(parent?.__InternalDatastoreKey__);
            }
            return false;
        }

        /// <summary>
        /// Match if the array property contains the target value.
        /// </summary>
        /// <param name="values">The string array property to query against.</param>
        /// <param name="target">The string for the array to contain.</param>
        /// <returns>True if the target value is in the property array.</returns>
        public static bool IsAnyString(this string[]? values, string target)
        {
            return values != null && values.Contains(target);
        }

        /// <summary>
        /// Match if the property is one of the values specified by <paramref name="target"/>. A maximum of 30 values is permitted by Firestore; any more than this and you will receive an error.
        /// </summary>
        /// <param name="value">The property to query against.</param>
        /// <param name="target">The target values that must match in order for an entity to be returned.</param>
        /// <returns>True if the property value is in the target array.</returns>
        public static bool IsOneOfString(this string? value, string[] target)
        {
            ArgumentNullException.ThrowIfNull(target);

            // This check is also present in DefaultExpressionConverter, which is what enforces it client side for actual queries.
            if (target.Length > 30)
            {
                throw new InvalidOperationException("The target array for an 'IsOneOfString' has more than 30 entries to match against. Firestore only permits up to 30 entries for an 'IN' query.");
            }

            return value != null && target.Contains(value);
        }

        /// <summary>
        /// Match if the property is one of the values specified by <paramref name="target"/>. A maximum of 10 values is permitted by Firestore; any more than this and you will receive an error.
        /// </summary>
        /// <param name="value">The property to query against.</param>
        /// <param name="target">The target values that must not match in order for an entity to be returned.</param>
        /// <returns>True if the property value is not in the target array.</returns>
        public static bool IsNotOneOfString(this string? value, string[] target)
        {
            ArgumentNullException.ThrowIfNull(target);

            // This check is also present in DefaultExpressionConverter, which is what enforces it client side for actual queries.
            if (target.Length > 30)
            {
                throw new InvalidOperationException("The target array for an 'IsNotOneOfString' has more than 10 entries to match against. Firestore only permits up to 10 entries for a 'NOT-IN' query.");
            }

            return !(value != null && target.Contains(value));
        }

        /// <summary>
        /// Match if the array property contains the target value.
        /// </summary>
        /// <param name="values">The untyped key array property to query against.</param>
        /// <param name="target">The untyped key for the array to contain.</param>
        /// <returns>True if the target value is in the property array.</returns>
        public static bool IsAnyKey(this UntypedKey[]? values, UntypedKey target)
        {
            return values != null && values.Contains(target);
        }

        /// <summary>
        /// Match if the array property contains the target value.
        /// </summary>
        /// <param name="values">The typed key array property to query against.</param>
        /// <param name="target">The typed key for the array to contain.</param>
        /// <returns>True if the target value is in the property array.</returns>
        public static bool IsAnyKey<[DynamicallyAccessedMembers(DynamicReferencePolicy.ModelPolicy)] T>(this Key<T>[]? values, Key<T> target) where T : class, IModel, new()
        {
            return values != null && values.Contains(target);
        }
    }
}
