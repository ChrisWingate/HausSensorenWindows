using System;
using System.Collections.Generic;
using System.Text;

namespace HausSensoren.Core;

public sealed record GespeicherteKnotenMessung<TMessung>(
    long Id,
    DateTimeOffset ZeitUtc,
    TMessung Messung
) where TMessung : KnotenMessung;
