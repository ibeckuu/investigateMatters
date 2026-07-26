using InvestigateMatters.Application;
using InvestigateMatters.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvestigateMatters.Infrastructure;

public sealed class InvestigateMatterService(InvestigateDbContextFactory factory)
    : IInvestigateMatterService
{
    public async Task<IReadOnlyList<MatterListItemDto>> SearchAsync(
        MatterSearchCondition condition, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        var query = db.InvestigateMatters.AsNoTracking();
        if (!condition.IncludeClosed)
        {
            query = query.Where(x => !x.IsClosed);
        }

        if (condition.SalesPersonId.HasValue)
        {
            query = query.Where(x => x.SalesPersonId == condition.SalesPersonId.Value);
        }

        if (condition.ItemNumber.HasValue)
        {
            query = query.Where(x => x.ItemNumber == condition.ItemNumber.Value);
        }

        return await query
            .OrderByDescending(x => x.EntryDate)
            .ThenByDescending(x => x.MatterId)
            .Select(x => new MatterListItemDto(
                x.MatterId,
                x.EntryDate,
                x.SalesPersonId,
                x.SalesPerson.KanjiLast + " " + x.SalesPerson.KanjiFirst,
                x.ItemNumber,
                x.Item.Description,
                x.IsClosed))
            .ToListAsync(cancellationToken);
    }

    public async Task<MatterEditDto?> GetAsync(
        int matterId, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        return await db.InvestigateMatters.AsNoTracking()
            .Where(x => x.MatterId == matterId)
            .Select(x => new MatterEditDto
            {
                MatterId = x.MatterId,
                SalesPersonId = x.SalesPersonId,
                CustomerName = x.CustomerName,
                ComplaintSheetNumber = x.ComplaintSheetNumber,
                TecAcceptNumber = x.TecAcceptNumber,
                Task = x.Task,
                ItemNumber = x.ItemNumber,
                EntryDate = x.EntryDate,
                DueDate = x.DueDate,
                ReceiveDate = x.ReceiveDate,
                FirstActionDate = x.FirstActionDate,
                FirstAction = x.FirstAction,
                Situation = x.Situation,
                ComplaintNumber = x.ComplaintNumber,
                ComplaintOpenDate = x.ComplaintOpenDate,
                LtdShippingDate = x.LtdShippingDate,
                LtdAnswerDate = x.LtdAnswerDate,
                LtdAnswer = x.LtdAnswer,
                IsClosed = x.IsClosed,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int> SaveAsync(MatterEditDto dto, CancellationToken cancellationToken = default)
    {
        DtoValidator.Validate(dto);
        await using var db = factory.Create();
        await EnsureReferencesAsync(db, dto.SalesPersonId, dto.ItemNumber, cancellationToken);

        InvestigateMatter entity;
        if (dto.MatterId == 0)
        {
            entity = new InvestigateMatter();
            db.InvestigateMatters.Add(entity);
        }
        else
        {
            entity = await db.InvestigateMatters.SingleOrDefaultAsync(
                x => x.MatterId == dto.MatterId, cancellationToken)
                ?? throw new BusinessValidationException(["指定された案件が見つかりません。"]);
        }

        entity.SalesPersonId = dto.SalesPersonId;
        entity.CustomerName = dto.CustomerName.Trim();
        entity.ComplaintSheetNumber = Normalize(dto.ComplaintSheetNumber);
        entity.TecAcceptNumber = Normalize(dto.TecAcceptNumber);
        entity.Task = Normalize(dto.Task);
        entity.ItemNumber = dto.ItemNumber;
        entity.EntryDate = dto.EntryDate;
        entity.DueDate = dto.DueDate;
        entity.ReceiveDate = dto.ReceiveDate;
        entity.FirstActionDate = dto.FirstActionDate;
        entity.FirstAction = Normalize(dto.FirstAction);
        entity.Situation = Normalize(dto.Situation);
        entity.ComplaintNumber = dto.ComplaintNumber;
        entity.ComplaintOpenDate = dto.ComplaintOpenDate;
        entity.LtdShippingDate = dto.LtdShippingDate;
        entity.LtdAnswerDate = dto.LtdAnswerDate;
        entity.LtdAnswer = Normalize(dto.LtdAnswer);
        entity.IsClosed = dto.IsClosed;

        await db.SaveChangesAsync(cancellationToken);
        return entity.MatterId;
    }

    private static async Task EnsureReferencesAsync(
        InvestigateDbContext db, int salesPersonId, int itemNumber,
        CancellationToken cancellationToken)
    {
        if (!await db.SalesPersons.AnyAsync(x => x.SalesPersonId == salesPersonId, cancellationToken))
        {
            throw new BusinessValidationException(["選択された営業担当が見つかりません。"]);
        }

        if (!await db.Items.AnyAsync(x => x.ItemNumber == itemNumber, cancellationToken))
        {
            throw new BusinessValidationException(["選択されたアイテムが見つかりません。"]);
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class ItemHandlingService(InvestigateDbContextFactory factory)
    : IItemHandlingService
{
    public async Task<IReadOnlyList<HandlingListItemDto>> SearchAsync(
        HandlingSearchCondition condition, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        var query = db.ItemHandlings.AsNoTracking();
        if (!condition.IncludeClosed)
        {
            query = query.Where(x => !x.IsClosed);
        }

        return await query.OrderBy(x => x.EntryDate).ThenBy(x => x.HandlingId)
            .Select(x => new HandlingListItemDto(
                x.HandlingId,
                x.EntryDate,
                x.ReceiveDate,
                x.SalesPersonId,
                x.SalesPerson.KanjiLast + " " + x.SalesPerson.KanjiFirst,
                x.ItemNumber,
                x.Item.Description,
                x.ReceiveQty,
                x.AfQty,
                x.IsClosed))
            .ToListAsync(cancellationToken);
    }

    public async Task<HandlingEditDto?> GetAsync(
        int handlingId, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        return await db.ItemHandlings.AsNoTracking()
            .Where(x => x.HandlingId == handlingId)
            .Select(x => new HandlingEditDto
            {
                HandlingId = x.HandlingId,
                EntryDate = x.EntryDate,
                ReceiveDate = x.ReceiveDate,
                SalesPersonId = x.SalesPersonId,
                ItemNumber = x.ItemNumber,
                ReceiveQty = x.ReceiveQty,
                AfQty = x.AfQty,
                IsClosed = x.IsClosed,
                HandlingDate = x.HandlingDate,
                ReturnToSalesQty = x.ReturnToSalesQty,
                ReturnToWarehouseQty = x.ReturnToWarehouseQty,
                ReturnToLtdQty = x.ReturnToLtdQty,
                ScrapeQty = x.ScrapeQty,
                HandlingDetail = x.HandlingDetail,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int> SaveAsync(HandlingEditDto dto, CancellationToken cancellationToken = default)
    {
        DtoValidator.Validate(dto);
        await using var db = factory.Create();
        if (!await db.SalesPersons.AnyAsync(x => x.SalesPersonId == dto.SalesPersonId, cancellationToken)
            || !await db.Items.AnyAsync(x => x.ItemNumber == dto.ItemNumber, cancellationToken))
        {
            throw new BusinessValidationException(["営業担当またはアイテムが見つかりません。"]);
        }

        ItemHandling entity;
        if (dto.HandlingId == 0)
        {
            entity = new ItemHandling();
            db.ItemHandlings.Add(entity);
        }
        else
        {
            entity = await db.ItemHandlings.SingleOrDefaultAsync(
                x => x.HandlingId == dto.HandlingId, cancellationToken)
                ?? throw new BusinessValidationException(["指定された処理情報が見つかりません。"]);
        }

        entity.EntryDate = dto.EntryDate;
        entity.ReceiveDate = dto.ReceiveDate;
        entity.SalesPersonId = dto.SalesPersonId;
        entity.ItemNumber = dto.ItemNumber;
        entity.ReceiveQty = dto.ReceiveQty;
        entity.AfQty = dto.AfQty;
        entity.IsClosed = dto.IsClosed;
        entity.HandlingDate = dto.HandlingDate;
        entity.ReturnToSalesQty = dto.ReturnToSalesQty;
        entity.ReturnToWarehouseQty = dto.ReturnToWarehouseQty;
        entity.ReturnToLtdQty = dto.ReturnToLtdQty;
        entity.ScrapeQty = dto.ScrapeQty;
        entity.HandlingDetail = string.IsNullOrWhiteSpace(dto.HandlingDetail)
            ? null : dto.HandlingDetail.Trim();

        await db.SaveChangesAsync(cancellationToken);
        return entity.HandlingId;
    }
}

public sealed class MasterDataService(InvestigateDbContextFactory factory) : IMasterDataService
{
    public async Task<IReadOnlyList<SalesPersonDto>> SearchSalesPersonsAsync(
        string? query, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        var source = db.SalesPersons.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            source = source.Where(x =>
                (x.KanjiLast + " " + x.KanjiFirst).Contains(text)
                || (x.KanaLast + " " + x.KanaFirst).Contains(text));
        }

        var ordered = source.OrderBy(x => x.KanaLast).ThenBy(x => x.KanaFirst);
        IQueryable<SalesPerson> results = ordered;
        if (!string.IsNullOrWhiteSpace(query))
        {
            results = ordered.Take(20);
        }

        return await results
            .Select(x => new SalesPersonDto(
                x.SalesPersonId, x.KanjiLast, x.KanjiFirst, x.KanaLast, x.KanaFirst))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ItemDto>> SearchItemsAsync(
        string? query, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        var source = db.Items.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            source = source.Where(x =>
                x.ItemNumber.ToString().StartsWith(text) || x.Description.Contains(text));
        }

        var ordered = source.OrderBy(x => x.ItemNumber);
        IQueryable<Item> results = ordered;
        if (!string.IsNullOrWhiteSpace(query))
        {
            results = ordered.Take(20);
        }

        return await results
            .Select(x => new ItemDto(x.ItemNumber, x.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<SalesPersonDto> SaveSalesPersonAsync(
        SalesPersonDto dto, CancellationToken cancellationToken = default)
    {
        DtoValidator.Validate(dto);
        await using var db = factory.Create();
        SalesPerson entity;
        if (dto.SalesPersonId == 0)
        {
            entity = new SalesPerson();
            db.SalesPersons.Add(entity);
        }
        else
        {
            entity = await db.SalesPersons.SingleOrDefaultAsync(
                x => x.SalesPersonId == dto.SalesPersonId, cancellationToken)
                ?? throw new BusinessValidationException(["営業担当が見つかりません。"]);
        }

        entity.KanjiLast = dto.KanjiLast.Trim();
        entity.KanjiFirst = dto.KanjiFirst.Trim();
        entity.KanaLast = dto.KanaLast.Trim();
        entity.KanaFirst = dto.KanaFirst.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return new SalesPersonDto(entity.SalesPersonId, entity.KanjiLast, entity.KanjiFirst,
            entity.KanaLast, entity.KanaFirst);
    }

    public async Task<ItemDto> SaveItemAsync(
        ItemDto dto, CancellationToken cancellationToken = default)
    {
        DtoValidator.Validate(dto);
        await using var db = factory.Create();
        var entity = await db.Items.SingleOrDefaultAsync(
            x => x.ItemNumber == dto.ItemNumber, cancellationToken);
        if (entity is null)
        {
            entity = new Item { ItemNumber = dto.ItemNumber };
            db.Items.Add(entity);
        }

        entity.Description = dto.Description.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return new ItemDto(entity.ItemNumber, entity.Description);
    }
}
