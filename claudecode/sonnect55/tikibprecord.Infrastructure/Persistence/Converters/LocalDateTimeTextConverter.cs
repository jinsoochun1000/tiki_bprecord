using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using tikibprecord.Core.Domain.Constants;

namespace tikibprecord.Infrastructure.Persistence;

/// <summary>
/// DateTime ↔ 'yyyy-MM-dd HH:mm:ss' (19자, 초 미만 버림).
/// 이 형식은 문자열 정렬과 시간 정렬이 같으므로 기간 조회·정렬을 DB에서 그대로 할 수 있다.
/// </summary>
public sealed class LocalDateTimeTextConverter() : ValueConverter<DateTime, string>(
    v => v.ToString(CodeValues.DateTimeFormat, CultureInfo.InvariantCulture),
    v => DateTime.ParseExact(v, CodeValues.DateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None));
