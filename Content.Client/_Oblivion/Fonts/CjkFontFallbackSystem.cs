// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Oblivion.Fonts;

/// <summary>
/// As tags de markup ([font], [italic], [bold], [bolditalic]) resolvem um FontPrototype de um só arquivo,
/// sem a pilha de fallback da NotoFontFamilyStack. Sem isso o chinês (zh-CN) sai como quadradinhos
/// no chat. Aqui cada fonte de tag vira uma StackedFont com a Noto Sans SC atrás da fonte original.
/// </summary>
public sealed partial class CjkFontFallbackSystem : EntitySystem
{
    [Dependency] private IResourceCache _resourceCache = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private FontTagHijackHolder _hijackHolder = default!;

    private static readonly ResPath CjkRegular = new("/Fonts/NotoSans/NotoSansSC-Regular.ttf");
    private static readonly ResPath CjkBold = new("/Fonts/NotoSans/NotoSansSC-Bold.ttf");

    private readonly Dictionary<(string, int), Font> _cache = new();
    private FontTagHijack? _previous;

    public override void Initialize()
    {
        base.Initialize();

        _previous = _hijackHolder.Hijack;
        _hijackHolder.Hijack = Resolve;
        _prototypeManager.PrototypesReloaded += OnPrototypesReloaded;
        _hijackHolder.HijackUpdated();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _prototypeManager.PrototypesReloaded -= OnPrototypesReloaded;
        if (_hijackHolder.Hijack == Resolve)
            _hijackHolder.Hijack = _previous;
        _cache.Clear();
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<FontPrototype>())
            _cache.Clear();
    }

    private Font? Resolve(ProtoId<FontPrototype> protoId, int size)
    {
        if (_previous?.Invoke(protoId, size) is { } overridden)
            return overridden;

        var key = (protoId.Id, size);
        if (_cache.TryGetValue(key, out var cached))
            return cached;

        if (!_prototypeManager.TryIndex(protoId, out var proto)
            && !_prototypeManager.TryIndex<FontPrototype>(FontTag.DefaultFont, out proto))
        {
            return null;
        }

#pragma warning disable CS0618 // FontPrototype.Path é obsoleto, mas é o que a FontTag do engine usa
        var path = proto.Path;
#pragma warning restore CS0618

        var cjkPath = path.Filename.Contains("Bold") ? CjkBold : CjkRegular;
        Font font = new VectorFont(_resourceCache.GetResource<FontResource>(path), size);

        // Fontes que já são a SC (ou sem o arquivo da SC) ficam como estão.
        if (path != CjkRegular && path != CjkBold
            && _resourceCache.TryGetResource<FontResource>(cjkPath, out var cjk))
        {
            font = new StackedFont(font, new VectorFont(cjk, size));
        }

        _cache[key] = font;
        return font;
    }
}
