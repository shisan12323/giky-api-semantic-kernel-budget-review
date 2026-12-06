using GikyPlanning;
using Microsoft.SemanticKernel;

const string fixture = """
{"currency":"USD","items":[
  {"amountUsd":"0.120000","unit":"second","durationSeconds":5,"outputs":2,"referenceImages":3,
   "fee":{"amountUsd":"0.002000","free":1}},
  {"amountUsd":"0.030000","unit":"image","durationSeconds":0,"outputs":3,"referenceImages":0}
]}
""";

var kernel = Kernel.CreateBuilder().Build();
var plugin = kernel.ImportPluginFromObject(new MediaBudgetPlugin(), "GikyBudget");
if (plugin.FunctionCount != 1)
    throw new InvalidOperationException("Only the budget review function may be registered.");

async Task<BudgetReview> Review(string quote, string budget)
{
    var result = await kernel.InvokeAsync("GikyBudget", "review_saved_media_budget",
        new KernelArguments { ["quoteJson"] = quote, ["budgetUsd"] = budget });
    return result.GetValue<BudgetReview>()
        ?? throw new InvalidOperationException("Missing typed review");
}

var exact = await Review(fixture, "1.294000");
if (exact != new BudgetReview("within_saved_budget", 1.290000M, 0.004000M, 1.294000M, 1.294000M, 2))
    throw new InvalidOperationException("Exact cap or separate fees did not match");
if ((await Review(fixture, "1.293999")).Outcome != "exceeds_saved_budget")
    throw new InvalidOperationException("Cap did not reject the overage");

try
{
    await Review(fixture.Replace("\"USD\"", "\"EUR\""), "2.0");
    throw new InvalidOperationException("Mixed currency was accepted");
}
catch (Exception error) when (error.GetBaseException() is ArgumentException)
{
    // A wrapped native Kernel error retains the input validation cause.
}

Console.WriteLine("Semantic Kernel 1.83.0 invoked the native saved-budget plugin and verified base, fees, cap, and currency.");
