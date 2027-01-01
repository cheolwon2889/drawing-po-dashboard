namespace OrderApi.Models;

public class OrderItemDto {
    public string Name { get; set; } = "";
    public string Mat { get; set; } = "";

    public decimal T { get; set;}
    public decimal W { get; set;}
    public decimal L { get; set;}

    public int Qty { get; set; }
    public string Vendor { get; set;} = "";
    public string Note { get; set; } = "";
}

public class CreateBatchRequest {
    public string Title { get; set;} = "";
    public List<OrderItemDto> Items { get; set;} = new();
}

public class OrderBatch {
    public int Id {get; set;}
    public string Title { get; set;} = "";

    // 초기값 "접수"
    public string  Stage { get ; set; } ="접수";
    public DateTime CreatedAt { get; set;}
    public List<OrderItemDto> Items { get; set; } = new();
}

// patch 요청 전용 DTO 분리
public class UpdateStageRequest
{
    public string Stage {get; set;} = "";
}
