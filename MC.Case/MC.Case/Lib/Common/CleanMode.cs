using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib.Common
{
    /// <summary>
    /// 清空模式
    /// </summary>
    public enum CleanMode
    {
        /// <summary>
        /// 不清空
        /// </summary>
        Normal = 0x00,

        /// <summary>
        /// 清空锁存之外的
        /// </summary>
        WithoutLock = 0x01,

        /// <summary>
        /// 全部清空
        /// </summary>
        All = 0x02
    }
}
