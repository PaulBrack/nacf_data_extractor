using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;

Console.Write("Enter your Squarespace API key: ");
string? apiKey = Console.ReadLine()?.Trim();

if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("❌ API key is required. Exiting...");
    return;
}

string apiVersion = "1.0"; // check latest version
string baseUrl = $"https://api.squarespace.com/{apiVersion}/commerce/orders";

Console.WriteLine("\nFetching Squarespace orders...\n");

using (HttpClient client = new HttpClient())
{
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    client.DefaultRequestHeaders.Add("User-Agent", "MySquarespaceApp/1.0");

    string? nextCursor = null;
    int page = 1;
    var allOrders = new List<JsonNode>();

    try
    {
        do
        {
            string url = baseUrl;
            if (!string.IsNullOrEmpty(nextCursor))
                url += $"?cursor={nextCursor}";
            HttpResponseMessage response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"❌ Failed to fetch orders (HTTP {response.StatusCode})");
                string error = await response.Content.ReadAsStringAsync();
                Console.WriteLine(error);
                break;
            }

            string json = await response.Content.ReadAsStringAsync();
            JsonNode? root = JsonNode.Parse(json);

            if (root?["result"] is JsonArray ordersArray)
            {
                foreach (var order in ordersArray)
                {
                    if (order != null)
                        allOrders.Add(order);
                }
            }

            nextCursor = root?["pagination"]?["nextPageCursor"]?.ToString();

            Console.WriteLine($"Page {page} retrieved, total so far: {allOrders.Count}");
            page++;

            // Rate limit: 200ms between requests
            await Task.Delay(200);

        } while (!string.IsNullOrEmpty(nextCursor));

        Console.WriteLine("\n🏁 All pages fetched successfully.");
        Console.WriteLine($"📦 Total orders retrieved: {allOrders.Count}\n");

        // --- 🧩 Sort all orders by creation date ---
        allOrders = allOrders
            .Select(o => new
            {
                Node = o,
                Created = DateTime.TryParse(o?["createdOn"]?.ToString(), out var dt) ? dt : DateTime.MinValue
            })
            .OrderBy(x => x.Created)
            .Select(x => x.Node)
            .ToList();


        Console.WriteLine(allOrders.Last().ToString());
        string? a = Console.ReadLine()?.Trim();

    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ Error: {ex.Message}");
    }
}
