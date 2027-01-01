# RadarTrainer

A standalone Blazor WebAssembly app targeting .NET 10.

## Run locally

Install the .NET 10 SDK and run `dotnet run --project RadarTrainer.csproj`. Open the URL printed by the development server.

## Lessons

The ordered sections and their lessons are in `wwwroot\data\course.json`; the first lesson is the home page. `Pages\Home.razor` renders every lesson, so lessons do not have individual page files. Previous and next links follow the order across sections. Lessons can be opened directly at `lessons/<id>` and are currently all accessible; knowledge-check results are not saved between visits.

### Naming and numbering

- **Lesson ID:** A stable identifier such as `lesson08`. It is used in the course map, the lesson JSON filename and the URL. Use the `lesson` prefix followed by a number padded to at least two digits.
- **Lesson number:** A unique, positive course-wide number, such as `8`. The number in the course map must match the number in the lesson JSON; keep it stable once assigned.
- **Display number:** Generated from the lesson's position in the course map, such as `2-2` for the second lesson in the second section. Reordering sections or lessons changes display numbers, but not IDs or URLs.

For example, **Gain** is the second lesson in the Operation section:

| Item | Location or value |
| --- | --- |
| Course map | `wwwroot\data\course.json` |
| Lesson ID | `lesson08` |
| Lesson number | `8` |
| Display number | `2-2` |
| Lesson content | `wwwroot\data\lessons\lesson08.json` |
| Image folder, if needed | `wwwroot\images\lesson08\` |
| Route | `/lessons/lesson08` (relative to the application base URL) |

### Adding a lesson

1. Choose an unused lesson number and create the corresponding zero-padded ID, for example number `17` and ID `lesson17`.
2. Add the ID, number and title to the intended section in `wwwroot\data\course.json`. Its position determines the display number and navigation order.
3. Create `wwwroot\data\lessons\lesson17.json`. Use the same `id` and `number` as the course map, and set `courseId` to the course map's `id`.
4. If the lesson needs images, place them in `wwwroot\images\lesson17\` and refer to them using paths relative to `wwwroot`, such as `images/lesson17/gain-control-comparison.svg`.
5. Follow existing lesson JSON files for content blocks and knowledge checks, then check the lesson and its navigation in the app.

Use camelCase JSON property names. Store questions in a `knowledgeChecks` array, even when the lesson has only one question. Use `singleChoice` with `correctAnswerId` for one correct option, or `multipleChoice` with `correctAnswerIds` for multiple correct options. Multiple-choice answers are marked correct only when the selected options exactly match the configured correct IDs. Existing content block types include `text`, `image`, `knowledgePoint` and `warning`. Use descriptive image filenames such as `gain-too-low.svg` or `gain-control-comparison.svg` rather than generic names such as `image1.svg`.

## Simulator

The `simulator` page is a simplified training display, not a navigation aid. `Services\Simulator\RadarSimulationEngine.cs` decides what is visible and `wwwroot\js\radarRenderer.js` only draws it.

The chart is fictional. `wwwroot\data\charts\training-harbour.json` lists the outlines of land and shoals, structures, navigation marks and labels in nautical miles from the top-left (x east, y south). `ChartBuilder.cs` adds natural coastline detail and invented soundings, `chartPainter.js` draws it, and the radar returns come from the same coastline and marks, so editing a point updates both.

A scenario is a JSON file in `wwwroot\data\scenarios\` that names its chart with `chartId`. `route` is the vessel's track, `targets` and `rain` are simulated returns (a target with `speedKnots` and `courseDegrees` moves, and the moving target's TMA figures are shown as ideal values with no tracking error).

## Deploy to GitHub Pages

1. In the GitHub repository, open **Settings > Pages** and set **Build and deployment > Source** to **GitHub Actions**. GitHub Pages must be available for the repository's visibility and plan.
2. Push to the `Main` branch, or run the **Deploy to GitHub Pages** workflow manually from the Actions tab. If the deployment branch changes, update the workflow trigger.
3. Once deployment succeeds, open `https://johnpmaguire.github.io/RadarTrainer2/`. The deployment environment also reports the site URL.

The workflow publishes the app and sets its base path to the repository name before publishing, so local development continues to use `/` and the offline asset manifest matches the deployed files. The `404.html` redirect supports direct navigation and refreshes on client-side routes. This workflow assumes a project site at `/<repository-name>/`; a custom domain or user/organization site at the domain root requires a different base path.

After deployment, verify the home page and a direct link to a client-side route in a fresh browser session. The published app uses a service worker for offline support, so check that an updated deployment is picked up as well. GitHub Pages serves static files only; any future server-side functionality requires a separate backend.
