using IdanMarkovApp.Model;

namespace IdanMarkovApp.ViewModels
{
    /// <summary>
    /// Wrapper around a public Hobby that carries an IsAlreadyAdded flag
    /// so the Discover view can hide the + button for hobbies the user already has.
    /// </summary>
    public class PublicHobbyItemViewModel
    {
        public Hobby Hobby { get; }

        /// <summary>True when the user already has an active or archived hobby with the same name.</summary>
        public bool IsAlreadyAdded { get; }

        /// <summary>Inverse of IsAlreadyAdded — drives the add-button visibility.</summary>
        public bool IsNotAdded => !IsAlreadyAdded;

        public PublicHobbyItemViewModel(Hobby hobby, bool isAlreadyAdded)
        {
            Hobby = hobby;
            IsAlreadyAdded = isAlreadyAdded;
        }
    }
}
