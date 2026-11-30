namespace Progressive.HtmlRendering.API.Tests;

public sealed class GridRendererTests
{
    [Fact]
    public async Task SingleGrid_RendersHeadingsAndRowValues()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [
                { "field": "businessUnit", "title": "Business Unit", "bold": true },
                { "field": "open", "title": "Open Tickets", "align": "right" }
              ],
              "rows": [
                { "businessUnit": "BU1", "open": 5 },
                { "businessUnit": "BU2", "open": 2 }
              ]
            }
          ]
        }
        """);

        Assert.Contains(">Business Unit</th>", html);
        Assert.Contains(">Open Tickets</th>", html);
        Assert.Contains(">BU1</td>", html);
        Assert.Contains(">BU2</td>", html);
        Assert.Contains("align=\"right\"", html);
        Assert.Contains("font-weight:bold", html);
    }

    [Fact]
    public async Task MultipleGrids_WithDifferentColumns_RenderIndependently()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [ { "field": "jobNum", "title": "Job Number" }, { "field": "partNum", "title": "Part Number" } ],
              "rows": [ { "jobNum": "132378", "partNum": "ABC123" } ]
            },
            {
              "type": "grid",
              "columns": [ { "field": "closedBy", "title": "Closed By" }, { "field": "closedDate", "title": "Closed Date" }, { "field": "status", "title": "Status" } ],
              "rows": [ { "closedBy": "Quality", "closedDate": "25/11/2026", "status": "Closed" }, { "closedBy": "Production", "closedDate": "26/11/2026", "status": "Closed" } ]
            }
          ]
        }
        """);

        Assert.Equal(5, TestServices.CountOccurrences(html, "</th>"));
        Assert.Contains(">Part Number</th>", html);
        Assert.Contains(">Closed Date</th>", html);
        Assert.Contains(">ABC123</td>", html);
        Assert.Contains(">Production</td>", html);
        Assert.True(html.IndexOf("Job Number", StringComparison.Ordinal) < html.IndexOf("Closed By", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Grid_OnlyRendersExplicitlyDefinedColumns_InDefinedOrder()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [ { "field": "second", "title": "Second" }, { "field": "first", "title": "First" } ],
              "rows": [ { "first": "A-value", "second": "B-value", "internalCost": "SECRET-999" } ]
            }
          ]
        }
        """);

        Assert.DoesNotContain("SECRET-999", html);
        Assert.True(html.IndexOf("B-value", StringComparison.Ordinal) < html.IndexOf("A-value", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EmptyGrid_RendersConfiguredEmptyMessage()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            { "type": "grid", "emptyMessage": "Nothing outstanding.", "columns": [ { "field": "a" }, { "field": "b" } ], "rows": [] }
          ]
        }
        """);

        Assert.Contains("colspan=\"2\"", html);
        Assert.Contains("Nothing outstanding.", html);
    }

    [Fact]
    public async Task EmptyGrid_WithoutRows_UsesDefaultMessage()
    {
        var html = await TestServices.RenderAsync("""{ "components": [ { "type": "grid", "columns": [ { "field": "a" } ] } ] }""");

        Assert.Contains("No records to display.", html);
    }

    [Fact]
    public async Task NullAndMissingCellValues_RenderNullTextGracefully()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [ { "field": "name" }, { "field": "owner", "nullText": "Unassigned" }, { "field": "notes" } ],
              "rows": [ { "name": "Row1", "owner": null }, { "name": "Row2" } ]
            }
          ]
        }
        """);

        Assert.Equal(2, TestServices.CountOccurrences(html, ">Unassigned</td>"));
        Assert.Contains(">&nbsp;</td>", html);
    }

    [Fact]
    public async Task SupportsStringsIntegersDecimalsDatesAndBooleans()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [
                { "field": "text" },
                { "field": "integer" },
                { "field": "decimal", "format": "N2" },
                { "field": "date", "dataType": "date", "format": "dd MMM yyyy" },
                { "field": "flag" },
                { "field": "flag2", "trueText": "Active", "falseText": "Inactive" }
              ],
              "rows": [ { "text": "Hello", "integer": 42, "decimal": 1234.5, "date": "2026-11-25", "flag": true, "flag2": false } ]
            }
          ]
        }
        """);

        Assert.Contains(">Hello</td>", html);
        Assert.Contains(">42</td>", html);
        Assert.Contains(">1,234.50</td>", html);
        Assert.Contains(">25 Nov 2026</td>", html);
        Assert.Contains(">Yes</td>", html);
        Assert.Contains(">Inactive</td>", html);
    }

    [Fact]
    public async Task NumericAndDateFormatting_AppliesToNumericAndDateStrings()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "columns": [ { "field": "rate", "format": "P1" }, { "field": "closed", "format": "yyyy-MM-dd" } ],
              "rows": [ { "rate": 0.125, "closed": "25/11/2026" } ]
            }
          ]
        }
        """);

        Assert.Contains(">12.5%</td>", html);
        Assert.Contains(">2026-11-25</td>", html);
    }

    [Fact]
    public async Task TotalsRow_AggregatesNumericColumns()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "showTotals": true,
              "totalsLabel": "Grand Total",
              "columns": [ { "field": "unit" }, { "field": "open", "total": "sum" }, { "field": "value", "total": "average", "format": "N1" } ],
              "rows": [ { "unit": "A", "open": 5, "value": 10 }, { "unit": "B", "open": 7, "value": 15 } ]
            }
          ]
        }
        """);

        Assert.Contains(">Grand Total</td>", html);
        Assert.Contains(">12</td>", html);
        Assert.Contains(">12.5</td>", html);
    }

    [Fact]
    public async Task ConditionalFormatting_AppliesCellAndRowRules()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "striped": false,
              "columns": [
                { "field": "status" },
                {
                  "field": "open",
                  "conditionalFormatting": [ { "operator": "greaterThan", "value": 10, "color": "danger", "bold": true } ]
                }
              ],
              "rowFormatting": [ { "field": "status", "operator": "equals", "value": "Overdue", "color": "warning" } ],
              "rows": [
                { "status": "OK", "open": 25 },
                { "status": "Overdue", "open": 1 },
                { "status": "OK", "open": 3 }
              ]
            }
          ]
        }
        """);

        Assert.Contains("bgcolor=\"#CB0044\" style=\"background-color:#CB0044;color:#FFFFFF;", html);
        Assert.Equal(2, TestServices.CountOccurrences(html, "bgcolor=\"#F0AB00\""));
        Assert.Contains(">25</td>", html);
    }

    [Fact]
    public async Task ConditionalFormatting_TextStyle_ChangesTextColourOnly()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            {
              "type": "grid",
              "striped": false,
              "columns": [ { "field": "status", "conditionalFormatting": [ { "operator": "contains", "value": "fail", "color": "danger", "style": "text" } ] } ],
              "rows": [ { "status": "First Off FAIL" } ]
            }
          ]
        }
        """);

        Assert.Contains("background-color:#FFFFFF;color:#CB0044;", html);
    }

    [Theory]
    [InlineData("""{ "type": "grid", "columns": [] }""", "components[0].columns")]
    [InlineData("""{ "type": "grid", "columns": [ { "title": "No field" } ] }""", "components[0].columns[0].field")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "align": "middle" } ] }""", "components[0].columns[0].align")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "format": "<script>" } ] }""", "components[0].columns[0].format")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "width": "expression(alert(1))" } ] }""", "components[0].columns[0].width")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "dataType": "currency" } ] }""", "components[0].columns[0].dataType")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "total": "median" } ] }""", "components[0].columns[0].total")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "conditionalFormatting": [ { "operator": "like", "value": 1, "color": "danger" } ] } ] }""", "components[0].columns[0].conditionalFormatting[0].operator")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a", "conditionalFormatting": [ { "operator": "equals", "value": 1, "color": "#FF0000" } ] } ] }""", "components[0].columns[0].conditionalFormatting[0].color")]
    [InlineData("""{ "type": "grid", "columns": [ { "field": "a" } ], "rowFormatting": [ { "operator": "equals", "value": 1, "color": "danger" } ] }""", "components[0].rowFormatting[0].field")]
    [InlineData("""{ "type": "grid", "showTotals": true, "columns": [ { "field": "a" } ] }""", "components[0].showTotals")]
    public void InvalidGridDefinitions_ReturnValidationErrors(string component, string expectedKey)
    {
        var errors = TestServices.Validate($$"""{ "components": [ {{component}} ] }""");

        Assert.Contains(expectedKey, errors.Keys);
    }

    [Fact]
    public void Grid_ExceedingRowLimit_ReturnsValidationError()
    {
        var rows = string.Join(",", Enumerable.Range(0, 1001).Select(i => $$"""{ "a": {{i}} }"""));
        var errors = TestServices.Validate($$"""{ "components": [ { "type": "grid", "columns": [ { "field": "a" } ], "rows": [ {{rows}} ] } ] }""");

        Assert.Contains("components[0].rows", errors.Keys);
    }
}
