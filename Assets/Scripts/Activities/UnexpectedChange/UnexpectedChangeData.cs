using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeuroNest.Activities.UnexpectedChange
{
    public enum UnexpectedChangeScreen
    {
        Welcome,
        Instructions,
        LevelSelect,
        Gameplay,
        Results
    }

    public enum AdaptationStepPhase
    {
        ChooseCoping,
        ChoosePlanB
    }

    [Serializable]
    public class UnexpectedChangeScenario
    {
        public string scenarioId;
        public string[] scheduleTimes = new string[4];
        public string[] scheduleItems = new string[4];
        public int changedSlotIndex;

        public string unexpectedEventTitle;
        public string unexpectedEventDetail;

        public string[] copingOptions;
        public int bestCopingIndex;
        public string copingHint;

        public string[] planBOptions;
        public int bestPlanBIndex;
        public string planBHint;
        public string resolvedSlotLabel;
    }

    [Serializable]
    public class UnexpectedChangeLevelSpec
    {
        public int levelNumber;
        public string levelLabel;
        public string levelDescription;
        public int hintsAllowed;
        public List<UnexpectedChangeScenario> scenarios = new List<UnexpectedChangeScenario>();
    }

    /// <summary>
    /// Provides curated, child-friendly cognitive flexibility scenarios across
    /// Easy (1 change), Medium (2 changes), and Hard (3 changes) levels.
    /// </summary>
    public static class UnexpectedChangeCatalog
    {
        public static UnexpectedChangeLevelSpec GetLevelSpec(int level)
        {
            switch (Mathf.Clamp(level, 1, 3))
            {
                case 2:
                    return BuildMediumLevel();
                case 3:
                    return BuildHardLevel();
                default:
                    return BuildEasyLevel();
            }
        }

        private static UnexpectedChangeLevelSpec BuildEasyLevel()
        {
            return new UnexpectedChangeLevelSpec
            {
                levelNumber = 1,
                levelLabel = "Level 1: Easy",
                levelDescription = "1 unexpected change, 3 clear choices, 3 helpful hints.",
                hintsAllowed = 3,
                scenarios = new List<UnexpectedChangeScenario>
                {
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "easy_rain_recess",
                        scheduleTimes = new[] { "9:00 AM", "10:00 AM", "11:00 AM", "12:00 PM" },
                        scheduleItems = new[] { "Morning Circle", "Reading Time", "Outdoor Playground", "Lunch & Rest" },
                        changedSlotIndex = 2,
                        unexpectedEventTitle = "Surprise Change: Rainy Sky!",
                        unexpectedEventDetail = "It started raining, so the Outdoor Playground swings are wet today.",
                        copingOptions = new[]
                        {
                            "Take 3 slow belly breaths",
                            "Throw my crayons on the floor",
                            "Run outside into the rain"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Look for a choice that helps our body feel calm and safe indoors.",
                        planBOptions = new[]
                        {
                            "Play fun indoor gym games",
                            "Sit in a wet puddle outside",
                            "Cancel the whole school day"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "Think about a safe indoor way we can still move and have fun!",
                        resolvedSlotLabel = "Indoor Gym Games (Plan B)"
                    }
                }
            };
        }

        private static UnexpectedChangeLevelSpec BuildMediumLevel()
        {
            return new UnexpectedChangeLevelSpec
            {
                levelNumber = 2,
                levelLabel = "Level 2: Medium",
                levelDescription = "2 unexpected changes, 4 closer choices, 2 helpful hints.",
                hintsAllowed = 2,
                scenarios = new List<UnexpectedChangeScenario>
                {
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "med_rain_playground",
                        scheduleTimes = new[] { "9:00 AM", "10:15 AM", "11:15 AM", "12:15 PM" },
                        scheduleItems = new[] { "Morning Check-In", "Math Puzzles", "Outdoor Playground", "Lunch Box" },
                        changedSlotIndex = 2,
                        unexpectedEventTitle = "Surprise Change: Heavy Rain!",
                        unexpectedEventDetail = "Dark rain clouds arrived right before Outdoor Playground time.",
                        copingOptions = new[]
                        {
                            "Breathe slowly and ask about Plan B",
                            "Keep staring angrily at the window",
                            "Push my chair away and shout",
                            "Refuse to speak for an hour"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Calming our breath and checking the backup plan helps us adjust.",
                        planBOptions = new[]
                        {
                            "Join indoor relay and stretch games",
                            "Open the window and wait outside",
                            "Skip moving around completely",
                            "Start tomorrow's homework instead"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "Which Plan B still gives us active movement safely inside?",
                        resolvedSlotLabel = "Indoor Relay Games (Plan B)"
                    },
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "med_art_supplies",
                        scheduleTimes = new[] { "1:00 PM", "1:45 PM", "2:30 PM", "3:15 PM" },
                        scheduleItems = new[] { "Quiet Reading", "Watercolor Painting", "Music Circle", "Pack Backpack" },
                        changedSlotIndex = 1,
                        unexpectedEventTitle = "Surprise Change: Paint Spilled!",
                        unexpectedEventDetail = "The watercolor paint jars ran out before Watercolor Painting started.",
                        copingOptions = new[]
                        {
                            "Count to 5 and check other supplies",
                            "Tear up my drawing paper",
                            "Blame the classmate beside me",
                            "Hide under the art table"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Pause, count to 5, and look calmly at what supplies are ready.",
                        planBOptions = new[]
                        {
                            "Create colorful collage art with paper & glue",
                            "Keep dipping a dry brush in nothing",
                            "Throw away every marker in class",
                            "Walk home right now"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "How can we still enjoy creative art without watercolor jars?",
                        resolvedSlotLabel = "Paper Collage Art (Plan B)"
                    }
                }
            };
        }

        private static UnexpectedChangeLevelSpec BuildHardLevel()
        {
            return new UnexpectedChangeLevelSpec
            {
                levelNumber = 3,
                levelLabel = "Level 3: Hard",
                levelDescription = "3 back-to-back routine shifts, 4 tricky choices, 1 helpful hint.",
                hintsAllowed = 1,
                scenarios = new List<UnexpectedChangeScenario>
                {
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "hard_bus_late",
                        scheduleTimes = new[] { "8:30 AM", "9:30 AM", "10:30 AM", "11:30 AM" },
                        scheduleItems = new[] { "Show & Tell", "Science Table", "Garden Walk", "Snack Time" },
                        changedSlotIndex = 0,
                        unexpectedEventTitle = "Surprise Change: Bus Arrived Late!",
                        unexpectedEventDetail = "Morning traffic made the bus 15 minutes late, shortening Show & Tell.",
                        copingOptions = new[]
                        {
                            "Take a deep breath and share a quick highlight",
                            "Demand everyone restart the whole morning",
                            "Refuse to join any class activity",
                            "Keep interrupting Science Table"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Stay calm and adapt so you can still take a short turn.",
                        planBOptions = new[]
                        {
                            "Share 1 favorite fact now and finish at circle",
                            "Put my backpack back on and leave",
                            "Wait in the hallway during Science",
                            "Talk loudly while others read"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "Pick the balanced Plan B that respects the schedule and lets you share.",
                        resolvedSlotLabel = "Quick 1-Minute Share (Plan B)"
                    },
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "hard_rain_park",
                        scheduleTimes = new[] { "11:30 AM", "12:15 PM", "1:00 PM", "2:00 PM" },
                        scheduleItems = new[] { "Snack Time", "Outdoor Playground", "Puzzle Corner", "Story Circle" },
                        changedSlotIndex = 1,
                        unexpectedEventTitle = "Surprise Change: Sudden Shower!",
                        unexpectedEventDetail = "Rain wet the playground slide right after Snack Time ended.",
                        copingOptions = new[]
                        {
                            "Use calm hands and remind myself plans can flex",
                            "Sigh loudly until the bell rings",
                            "Grab my umbrella and sprint outdoors",
                            "Push the snack tray off the desk"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Flexible self-talk ('plans can flex') keeps us steady during changes.",
                        planBOptions = new[]
                        {
                            "Set up an indoor movement & balance course",
                            "Slide on the wet slide anyway",
                            "Sit with eyes closed for 45 minutes",
                            "Take someone else's puzzle pieces"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "Look for a safe, energetic indoor Plan B with classmates.",
                        resolvedSlotLabel = "Indoor Movement Course (Plan B)"
                    },
                    new UnexpectedChangeScenario
                    {
                        scenarioId = "hard_library_room",
                        scheduleTimes = new[] { "2:00 PM", "2:30 PM", "3:00 PM", "3:30 PM" },
                        scheduleItems = new[] { "Story Circle", "Library Visit", "Sticker Chart", "Home Time" },
                        changedSlotIndex = 1,
                        unexpectedEventTitle = "Surprise Change: Library Room Busy!",
                        unexpectedEventDetail = "Another grade is using the library room for a special book fair.",
                        copingOptions = new[]
                        {
                            "Shoulder drop & calm breath before picking Plan B",
                            "Cross arms and block the library door",
                            "Say 'Nothing ever goes right!' loudly",
                            "Hide behind the coat rack"
                        },
                        bestCopingIndex = 0,
                        copingHint = "Relaxing your shoulders and breathing gently prepares you for Plan B.",
                        planBOptions = new[]
                        {
                            "Pick books from the classroom reading basket",
                            "Stand outside the locked door waiting",
                            "Skip reading forever",
                            "Leave stickers on the floor"
                        },
                        bestPlanBIndex = 0,
                        planBHint = "Pick the practical reading option available right inside your room.",
                        resolvedSlotLabel = "Classroom Reading Basket (Plan B)"
                    }
                }
            };
        }
    }
}
