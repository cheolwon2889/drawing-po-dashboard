using Microsoft.AspNetCore.Mvc;
using OrderApi.Models;
using OrderApi.Repositories;

namespace OrderApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class  BatchesController : ControllerBase {
    

    private static readonly string[] AllowedStages = ["접수", "업체 전달", "가공 중", "입고 완료"];
    private readonly OrderRepository _repo;

    public BatchesController(OrderRepository repo)
    {
        _repo = repo;
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateBatchRequest request )
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Items.Count == 0)
            return BadRequest(new { message = "작업명과 품목이 1건 이상 필요합니다." });

        var batch = _repo.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = batch.Id }, batch);
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? vendor)
    {
        return Ok(_repo.GetAll(vendor));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var batch = _repo.GetById(id);
        if (batch is null)
            return NotFound(new { message = "해당 작업을 찾을 수 없습니다." });

        return Ok(batch);
    }
    [HttpPatch("{id:int}/stage")]
    public IActionResult UpdateStage(int id, [FromBody] UpdateStageRequest request)
    {
        if (!AllowedStages.Contains(request.Stage))
            return BadRequest(new { message = "허용되지 않은 진행 단계입니다." });

        if (!_repo.UpdateStage(id, request.Stage))
            return NotFound(new { message = "해당 작업을 찾을 수 없습니다." });

        return Ok(new { id, stage = request.Stage });
    }

     [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!_repo.Delete(id))
            return NotFound(new { message = "해당 작업을 찾을 수 없습니다." });
     
        return NoContent();
    }
}