using WmsClient.Contracts;

namespace WmsClient.ViewModels;

/// <summary>人员表格行：VO 的空值安全视图。</summary>
public sealed class PersonRow(PersonVO vo)
{
    public PersonVO Vo { get; } = vo;

    public long Id => Vo.Id;
    public string PersonCode => Vo.PersonCode ?? "";
    public string Name => Vo.Name ?? "";
    public string Gender => Vo.Gender ?? "";
    public string BirthDate => Vo.BirthDate ?? "";
    public string IdCard => Vo.IdCard ?? "";
    public string Phone => Vo.Phone ?? "";
    public string Hometown => Vo.Hometown ?? "";
    public string Address => Vo.Address ?? "";
    public string Remark => Vo.Remark ?? "";
}

/// <summary>物料表格行：库存去尾零展示。</summary>
public sealed class MaterialRow(MaterialVO vo)
{
    public MaterialVO Vo { get; } = vo;

    public long Id => Vo.Id;
    public string MaterialCode => Vo.MaterialCode ?? "";
    public string Name => Vo.Name ?? "";
    public string Spec => Vo.Spec ?? "";
    public string Unit => Vo.Unit ?? "";
    public string Stock => Services.Format.Decimal(Vo.Stock);
    public string Remark => Vo.Remark ?? "";
}
