using MC.Case.Lib.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib.Models
{
    /// <summary>
    /// 随机写word
    /// </summary>
    public class RadomWriteWordPara
    {
        /// <summary>
        /// 首地址
        /// </summary>
        public int Addr { get; set; }

        /// <summary>
        /// 存储区
        /// </summary>
        public Areas Area { get; set; }

        /// <summary>
        /// 要写进去的byte数组(如果直接传数字数组，则该属性不需要)
        /// </summary>
        public byte[] WriteBytes { get; set; }

        /// <summary>
        /// 要写进去的short
        /// </summary>
        public short WriteShort { get; set; }

        /// <summary>
        /// 要写进去的int
        /// </summary>
        public int WriteInt { get; set; }

    }
}
