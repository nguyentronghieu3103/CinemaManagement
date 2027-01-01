using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/distributors")]
public sealed class ManagerDistributorsController(DistributorService distributors) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) => RunAsync(_ => distributors.ListAsync(ct));

    [HttpPost]
    public Task<IActionResult> Create(ManagerDistributorInput input, CancellationToken ct) =>
        RunAsync(actor => distributors.CreateAsync(actor, input, ct));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, ManagerDistributorInput input, CancellationToken ct) =>
        RunAsync(actor => distributors.UpdateAsync(actor, id, input, ct));

    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => distributors.DeleteAsync(actor, id, ct));
}
