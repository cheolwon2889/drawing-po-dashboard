using Microsoft.AspNetCore.Mvc;
using OrderApi.Models;

namespace OrderApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class  BatchesController : ControllerBase {
    
    private static readonly List<OrderBatch> _batches = new();

    private static int _nextId = 1;

    [HttpPost]
    public IActionResult Create([FromBody] CreateBatchRequest request )
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Items.Count == 0 )
        {
            return BadRequest(new { message = "작업명과 품목이 1건 이상 필요합니다."});
        }

        var batch = new OrderBatch
        {
          Id = _nextId++,
          Title = request.Title.Trim(),
          CreatedAt = DateTime.Now,
          Items = request.Items  
        };

        _batches.Add(batch);

        return CreatedAtAction(nameof(GetById), new { id = batch.Id }, batch);
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? vendor)
    {
        IEnumerable<OrderBatch> query = _batches;

        if (!string.IsNullOrWhiteSpace(vendor)) {
            query = query.Where(b => b.Items.Any(i => i.Vendor == vendor));
        }

        var result = query
            .OrderByDescending(b=> b.CreatedAt).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var batch = _batches.FirstOrDefault(b=> b.Id == id);
        if (batch is null)
        {
            return NotFound(new {message = "해당 작업을 찾을 수 없습니다."});
        }

        return Ok(batch);
    }
}