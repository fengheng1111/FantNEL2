using System;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Common.Utils;

/**
 * 游戏版本工具
 */
public static class GameVersionUtil
{
    /**
     * 游戏版本名称转游戏ID，按 major.minor.patch 编码，patch 可省略
     * 1.6.4 > 1006004
     * 1.7.10 > 1007010
     * 1.20.6 > 1020006
     * 1.21.8 > 1021008
     * @param gameVersion 游戏版本名称
     * @return 游戏ID
     * @throws CodeException 版本号格式错误或超出可编码范围
     */
    public static int GameVersionToId(string gameVersion)
    {

        // 版本号不能为空，且格式为 major.minor.patch
        var parts = gameVersion.Trim().Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 2 or > 3)
        {
            var errorCode = new ErrorCode(500, $"不支持\"{gameVersion}\"此版本");
            throw errorCode.ThrowException(gameVersion);
        }

        // 1.20.6 -> major=1, minor=20, patch=6；1.8 -> patch 缺省为 0
        if (!int.TryParse(parts[0], out var major) || !int.TryParse(parts[1], out var minor))
        {
            var errorCode = new ErrorCode(500, $"无法解析版本号\"{gameVersion}\"");
            throw errorCode.ThrowException(gameVersion);
        }

        var patch = 0;
        if (parts.Length is 3)
        {
            if (!int.TryParse(parts[2], out patch))
            {
                var errorCode = new ErrorCode(500, $"无法解析版本号\"{gameVersion}\"");
                throw errorCode.ThrowException(gameVersion);
            }
        }

        // 防止 minor / patch 越界导致 ID 冲突
        if (major is >= 0 and <= 999 && minor is >= 0 and <= 999 && patch is >= 0 and <= 999)
        {
            return major * 1_000_000 + minor * 1_000 + patch;
        }

        {
            var errorCode = new ErrorCode(500, $"版本号\"{gameVersion}\"超出可编码范围");
            throw errorCode.ThrowException(gameVersion);
        }

    }
}
