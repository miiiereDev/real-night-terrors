using RealNightTerrors.UI;

namespace RealNightTerrors.Story
{
    /// <summary>
    /// Serious, clear, and respectful narrative lines for every story beat in Real Night Terrors.
    /// </summary>
    public static class StoryScriptData
    {
        public static readonly DialogueLine[] ExpositionLines =
        {
            new DialogueLine(
                "Narration",
                "It is late at night. The party behind you has quieted down, and the street ahead is nearly empty."),
            new DialogueLine(
                "Maya (You)",
                "Everyone already left in rideshares. My house is just a few blocks away—I need to stay alert and get home safely.")
        };

        public static readonly DialogueLine[] SuspicionLines =
        {
            new DialogueLine(
                "Maya (You)",
                "Wait... those footsteps behind me match my exact pace. Every time I speed up, he speeds up too."),
            new DialogueLine(
                "Maya (You)",
                "I shouldn't ignore my instincts. Let me cross to the other side of the street at the crosswalk up ahead to see if he follows.")
        };

        public static readonly DialogueLine[] StreetCrossConfirmedLines =
        {
            new DialogueLine(
                "Maya (You)",
                "He crossed right behind me. That isn't a coincidence—I am definitely being followed."),
            new DialogueLine(
                "Maya (You)",
                "I cannot lead him to my house. There is a well-lit local store ahead with a woman standing outside. I need to reach her and ask for help.")
        };

        public static readonly DialogueLine[] StoreWomanHelpLines =
        {
            new DialogueLine(
                "Maya (You)",
                "Hey! There you are—I've been looking everywhere for you!"),
            new DialogueLine(
                "Maya (You)",
                "(Keep calm and act like we know each other so he stays back. Use the four-finger Signal for Help so she knows I'm in danger.)",
                showFourFingerCallout: true),
            new DialogueLine(
                "Woman at the Store",
                "Oh—hey! Of course, come stand right here beside me. You're okay, I see your signal."),
            new DialogueLine(
                "Woman at the Store",
                "Stay close under the store lights. Open your phone right now and share your live location with your friends while I get help.")
        };

        public static readonly DialogueLine[] StoreWomanCallsPoliceLines =
        {
            new DialogueLine(
                "Woman at the Store",
                "Good—your friends have your location. I am calling the police now and keeping an eye on that man."),
            new DialogueLine(
                "Woman at the Store",
                "\"Hello, emergency services? A young woman is being followed outside Oak Street Store. Please send officers immediately.\"")
        };

        public static readonly DialogueLine[] PoliceArrivalLines =
        {
            new DialogueLine(
                "Police Officer",
                "We received the call and got here as quickly as possible. Are you hurt?"),
            new DialogueLine(
                "Maya (You)",
                "I'm shaken, but I'm safe. The woman outside the store stayed with me until you arrived."),
            new DialogueLine(
                "Police Officer",
                "You did the right thing by trusting your instincts, heading into a lit public area, and signaling for help. We have the suspect detained.")
        };

        public const string PoliceEscortNarration =
            "Officers escort the suspect into the police station. With the threat removed, you can now safely make your way home.";
    }
}
