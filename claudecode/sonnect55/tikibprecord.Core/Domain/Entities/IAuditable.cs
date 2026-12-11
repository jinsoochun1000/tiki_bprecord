namespace tikibprecord.Core.Domain.Entities;

/// <summary>생성·수정 시각을 저장 시점에 자동으로 채우는 엔터티</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }

    DateTime UpdatedAt { get; set; }
}
