# Progressive HTML Rendering Service

A stateless ASP.NET Core (.NET 11) Web API that turns a structured JSON document definition into styled HTML that works in email clients. Its main use is building email bodies for Epicor Kinetic notifications and scheduled reports, but it has no business-specific logic. Any internal application can use it.

The caller supplies the **data and document structure** (an ordered list of components). The API handles all **presentation**: corporate styling, inline CSS, table-based layout and Outlook compatibility.

---

## Architecture

```
HTMLRenderingService.csproj   (root namespace: Progressive.HtmlRendering.API)
├── Controllers      HtmlController (render/components/styles), HealthController
├── Models           HtmlRenderRequest, HtmlComponent, GridComponent, GridColumn, KpiItem,
│                    ConditionalFormattingRule, ComponentModels, RenderingContracts
├── Interfaces       IHtmlRenderingService, IComponentRenderer
├── Services         HtmlRenderingService (validation + orchestration)
├── Renderers        ComponentRendererBase<T> + one renderer per component type
├── Configuration    CorporateStyleOptions, RenderingOptions, ApiKeyOptions, DI registration, OpenAPI transformer
├── Helpers          HtmlHelper (encoding/URL/alignment), FormattingHelper (values, formats, rules), ColourHelper (tokens)
├── Layouts          EmailLayout (XHTML shell, MSO conditional comments, centred 680px container)
├── Middleware       ApiKeyMiddleware
└── tests/Progressive.HtmlRendering.API.Tests   (xUnit unit + integration tests)
```

**How a request is rendered**

1. `HtmlController` receives `HtmlRenderRequest`. System.Text.Json reads each component's `type`. All other properties go into a dynamic `Dictionary<string, JsonElement>` (`[JsonExtensionData]`).
2. `HtmlRenderingService.Validate` checks limits and component types. It then hands each component to its renderer's `Validate` method. Errors are returned as `ValidationProblemDetails` (HTTP 400).
3. The service looks up the renderer for each component in a type-keyed dictionary built from `IEnumerable<IComponentRenderer>`. There is no switch statement. A header is added automatically when a title or subtitle is supplied, and a footer when `showFooter` is true.
4. Each renderer binds the dynamic properties to its own model (`ComponentRendererBase<TModel>`) and writes HTML with `StringBuilder`.
5. `EmailLayout` wraps the body and footer fragments in a document that is safe for email clients.

**SOLID highlights:** one renderer per component (single responsibility). New components need no changes to existing code (open/closed). Renderers depend only on the `IComponentRenderer` abstraction. Styling is injected through `IOptions<CorporateStyleOptions>`.

---

## Installation

Prerequisites: .NET 11 SDK and Visual Studio 2026 (or the `dotnet` CLI).

```powershell
git clone <repository>
cd HTMLRenderingService
dotnet restore
dotnet build
dotnet test
dotnet run --launch-profile https
```

In Development, the Scalar API reference is at `https://localhost:7215/scalar` (OpenAPI document: `/openapi/v1.json`), and

---

## Configuration

All settings live in `appsettings.json` and can be overridden with environment variables (`Section__Property`) or IIS application settings.

### API key authentication (`ApiKeyAuthentication`)

| Setting | Default | Description |
|---|---|---|
except `/api/health`, `/scalar` and `/openapi`.
| `HeaderName` | `X-API-Key` | Request header that carries the key. |
| `Keys` | `[]` | Accepted keys. **Never commit keys.** If authentication is enabled and no keys are configured, every request is rejected (fail closed). |

Supply keys with environment variables, for example:

```powershell
setx ApiKeyAuthentication__Keys__0 "a-long-random-secret"
```

or with `dotnet user-secrets` during development.

### Rendering limits (`Rendering`)

| Setting | Default |
|---|---|
| `MaxRequestBodySizeBytes` | `1048576` (applied to Kestrel and IIS) |
| `MaxComponents` | `100` |
| `MaxGridColumns` | `30` |
| `MaxGridRows` | `1000` |
| `MaxKpiItemsPerSection` | `6` |
| `MaxConditionalFormattingRules` | `20` |
| `MaxSpacerHeight` | `200` |
| `MaxUrlLength` | `2048` |
| `CultureName` | `en-GB` (number/date formatting and date parsing) |
| `TimeZoneId` | `GMT Standard Time` (generated date/time) |
| `GeneratedDateTimeFormat` | `dd/MM/yyyy HH:mm` |
| `DefaultDateFormat` | `dd/MM/yyyy` |
| `AllowedUrlSchemes` | `https`, `http`, `mailto` |

### Corporate styling (`CorporateStyle`)

Company name, footer disclaimer, font family, content width, padding, spacing, font sizes, border radius and the colour palette. Colours must be `#RRGGBB` values. Invalid settings stop the application at startup.

### API documentation (`ApiDocumentation:Enabled`)

Turns on the OpenAPI document and the Scalar API reference UI. Defaults to on in Development and off elsewhere.

---

## API Endpoints

| Method | Route | Description | Response |
|---|---|---|---|
| `POST` | `/api/html/render` | Render a document | `200 text/html; charset=utf-8`, `400`, `401`, `413`, `415`, `500` (ProblemDetails) |
| `GET` | `/api/html/components` | Supported component types and descriptions | `200 application/json` |
| `GET` | `/api/html/styles` | Corporate colour tokens | `200 application/json` |
| `GET` | `/api/health` | Health status (no API key required) | `200 application/json` |

### Request root

| Property | Type | Default | Description |
|---|---|---|---|
| `title` | string | – | Document title (header banner). |
| `subtitle` | string | – | Document subtitle. |
| `showDate` | bool | `false` | Show the report date and time in the header (or in the footer if there is no header). |
| `showFooter` | bool | `true` | Include the corporate footer. |
| `components` | array | **required** | Ordered list of components. |

### Colour tokens

`primary` (#37424A) · `black` (#000000) · `danger` (#CB0044) · `info` (#00A9E0) · `warning` (#F0AB00, black text) · `success` (#278653) · `neutral` (#F4F6F7, slate text). Arbitrary colours and CSS are rejected.

---

## Supported Components

| Type | Properties |
|---|---|
| `header` | `title`, `subtitle`, `showDate`, `color` (defaults come from the request; added automatically) |
| `heading` | `text` **required**, `color` (default `black`, white text) |
| `text` | `text` **required**, `align` (`left`/`center`/`centre`/`right`), `bold` |
| `grid` | see below |
| `kpi` | `items` **required**: `[{ label, value, color, format }]`. Widths are distributed automatically. |
| `callout` | `title`, `text` **required**, `color` (`info`/`success`/`warning`/`danger`, default `info`) |
| `button` | `text` **required**, `url` **required** (absolute, permitted scheme), `color`, `align` |
| `divider` | `color` (optional token, defaults to the border colour) |
| `spacer` | `height` (px, default 20) |
| `footer` | `showDate` (added automatically when `showFooter` is true) |

### Grid

| Property | Default | Description |
|---|---|---|
| `columns` | **required** | Only these columns are rendered, in this order. |
| `rows` | `[]` | Array of objects (dynamic dictionaries). Field lookup is case-insensitive. Missing or null values are handled. |
| `striped` | `true` | Alternating row backgrounds. |
| `showHeader` | `true` | Show column headings. |
| `emptyMessage` | `No records to display.` | Shown when there are no rows. |
| `showTotals` / `totalsLabel` | `false` / `Total` | Totals row. Needs at least one column with `total`. |
| `rowFormatting` | – | Conditional rules applied to the whole row (`field` required). |

Column properties: `field` **required**, `title`, `align`, `width` (`25%`, `120`, `120px`), `bold`, `dataType` (`auto`/`string`/`number`/`date`/`boolean`), `format` (numeric: `N0`, `N2`, `C2`, `P1`, `F2`, `#,##0.00`; date: `dd/MM/yyyy`, `dd MMM yyyy HH:mm`), `nullText`, `trueText`, `falseText`, `total` (`sum`/`average`/`count`/`min`/`max`), `conditionalFormatting`.

Conditional rule: `field` (optional for column rules), `operator` (`equals`, `notEquals`, `greaterThan`, `greaterThanOrEqual`, `lessThan`, `lessThanOrEqual`, `contains`, `isEmpty`, `isNotEmpty`), `value`, `color` (token), `style` (`fill` default, or `text`), `bold`. The first matching rule wins. Comparisons are numeric when both sides are numbers, then date, then case-insensitive text.

---

## Example Payloads

### Daily summary

```json
{
  "title": "First Off Fail",
  "subtitle": "Daily Action Summary",
  "showDate": true,
  "showFooter": true,
  "components": [
	{ "type": "text", "text": "The following is an overview of outstanding tickets." },
	{ "type": "kpi", "items": [
	  { "label": "Open", "value": 12, "color": "primary" },
	  { "label": "New (24h)", "value": 4, "color": "info" },
	  { "label": "Closed (24h)", "value": 8, "color": "success" } ] },
	{ "type": "heading", "text": "Business Unit Overview" },
	{ "type": "grid", "showTotals": true,
	  "columns": [
		{ "field": "businessUnit", "title": "Business Unit", "bold": true },
		{ "field": "open", "title": "Open", "align": "right", "total": "sum",
		  "conditionalFormatting": [ { "operator": "greaterThan", "value": 4, "color": "danger" } ] },
		{ "field": "closed", "title": "Closed", "align": "right", "total": "sum" } ],
	  "rows": [
		{ "businessUnit": "BU1", "open": 5, "closed": 3 },
		{ "businessUnit": "BU2", "open": 2, "closed": 6 } ] },
	{ "type": "callout", "title": "Action Required", "text": "Please review all outstanding tickets.", "color": "warning" },
	{ "type": "button", "text": "Open Dashboard", "url": "https://example.com/dashboard", "color": "primary" }
  ]
}
```

### Formatting and an empty grid

```json
{
  "title": "Shipments",
  "components": [
	{ "type": "grid",
	  "columns": [
		{ "field": "shipDate", "title": "Date", "dataType": "date", "format": "dd MMM yyyy" },
		{ "field": "value", "title": "Value", "align": "right", "format": "N2" },
		{ "field": "invoiced", "title": "Invoiced", "align": "center", "trueText": "Yes", "falseText": "No" },
		{ "field": "carrier", "title": "Carrier", "nullText": "TBC" } ],
	  "rows": [ { "shipDate": "2026-11-25", "value": 1234.5, "invoiced": true, "carrier": null } ] },
	{ "type": "divider" },
	{ "type": "grid", "emptyMessage": "No late shipments.", "columns": [ { "field": "order", "title": "Order" } ], "rows": [] }
  ]
}
```

## Example Responses

**200 OK** (`Content-Type: text/html; charset=utf-8`):

```html
<!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" ...><html ...><head>...<!--[if mso]>...<![endif]--></head>
<body style="margin:0;padding:0;background-color:#F4F6F7;..."><table role="presentation" width="100%" ...> ... </table></body></html>
```

**400 Bad Request** (`application/problem+json`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "The render request is invalid.",
  "status": 400,
  "errors": {
	"components[0].type": [ "Unsupported component type 'chart'. Supported types: button, callout, divider, footer, grid, header, heading, kpi, spacer, text." ],
	"components[1].url": [ "The URL must be absolute and use one of the permitted schemes: https, http, mailto." ]
  }
}
```

**401 Unauthorized**: ProblemDetails with `"detail": "A valid API key must be supplied in the 'X-API-Key' header."`

---

## Epicor Function Integration (RestSharp)

```csharp
// Epicor Function (C#): build the document from BAQ/table data and render it to HTML.
var client = new RestSharp.RestClient("https://reports.internal.example.com/HtmlRendering");
var request = new RestSharp.RestRequest("api/html/render", RestSharp.Method.Post);
request.AddHeader("X-API-Key", apiKey); // read from a secure UD field / company configuration, never hardcoded

var rows = new System.Collections.Generic.List<object>();
foreach (var job in Db.JobHead.Where(j => j.Company == Session.CompanyID && j.JobReleased && !j.JobClosed).Take(50))
{
	rows.Add(new { jobNum = job.JobNum, partNum = job.PartNum, dueDate = job.DueDate });
}

var document = new
{
	title = "Open Jobs",
	subtitle = "Daily Summary",
	showDate = true,
	showFooter = true,
	components = new object[]
	{
		new { type = "kpi", items = new[] { new { label = "Open Jobs", value = rows.Count, color = "primary" } } },
		new { type = "heading", text = "Job Detail" },
		new
		{
			type = "grid",
			emptyMessage = "No open jobs.",
			columns = new object[]
			{
				new { field = "jobNum", title = "Job" },
				new { field = "partNum", title = "Part" },
				new { field = "dueDate", title = "Due", dataType = "date", format = "dd/MM/yyyy" }
			},
			rows = rows
		}
	}
};

request.AddJsonBody(document);
var response = client.Execute(request);

if (!response.IsSuccessful)
{
	throw new Ice.BLException($"HTML rendering failed ({(int)response.StatusCode}): {response.Content}");
}

string htmlBody = response.Content; // pass directly to the email body (IsBodyHtml = true)
```

---

## IIS Deployment

1. Install the **.NET 11 Hosting Bundle** on the server and restart IIS (`iisreset`).
2. Publish: `dotnet publish HTMLRenderingService.csproj -c Release -o C:\inetpub\HtmlRendering`.
3. In IIS Manager, create an Application Pool with **.NET CLR version: No Managed Code** and pipeline mode **Integrated**.
4. Create a Site or Application that points to the publish folder and uses that pool.
5. Configure secrets as environment variables in `web.config` (`<aspNetCore><environmentVariables>`) or through IIS Configuration Editor, for example `ApiKeyAuthentication__Keys__0`.
6. Bind HTTPS with a valid certificate. HTTPS redirection is enabled.
7. To raise the request size above IIS's default 30 MB filter, also set `requestFiltering/requestLimits@maxAllowedContentLength`. The application limit comes from `Rendering:MaxRequestBodySizeBytes`.
8. Check the deployment: `GET https://<host>/api/health`.

---

## Adding a New Component Renderer

1. Create a model in `Models` (for example `ProgressBarComponent { string? Label; decimal? Value; string? Color; }`).
2. Create a renderer in `Renderers` that derives from `ComponentRendererBase<TModel>`:

```csharp
public sealed class ProgressBarRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
	: ComponentRendererBase<ProgressBarComponent>(style, colours)
{
	public override string ComponentType => "progress";
	public override string Description => "Horizontal progress bar (0-100).";

	protected override void ValidateModel(ProgressBarComponent model, ComponentValidationContext context)
	{
		if (model.Value is null or < 0 or > 100) context.AddError("value", "Value must be between 0 and 100.");
		ValidateColour(context, "color", model.Color);
	}

	protected override void Render(ProgressBarComponent model, RenderContext context, StringBuilder html)
	{
		// Use HtmlHelper.Encode for all text, Colours.Resolve for colours and table-based markup.
	}
}
```

3. That's all. `AddComponentRenderers` registers every concrete `IComponentRenderer` in the assembly automatically, so no existing renderer, service or controller changes. Add xUnit tests for the new renderer.

**Planned extensions:** charts (server-side PNG generation embedded as CID or data images), images, status indicators, key-value tables, nested sections and multi-column layouts. All fit the same renderer contract. Printable reports can reuse the renderers with an alternative layout class.

---

## Security Summary

- All user text, grid values, titles and labels are HTML-encoded. Raw HTML and CSS are never accepted.
- Colours are limited to predefined tokens. Alignment, widths, data types, formats, operators and aggregates are checked against allow-lists.
- Button URLs must be absolute, use a permitted scheme and stay within the length limit.
- Request body size, component, column, row, KPI and rule counts are all limited by configuration.
- API keys are compared in constant time (over SHA-256 hashes), and authentication fails closed when no keys are configured.
- Request payloads are never logged. Errors use standard ProblemDetails responses.
