using Microsoft.Data.SqlClient;
using version1.Models;
using System.Data;

namespace version1.Services
{
    public class TruckIdleRepository
    {
        private readonly IConfiguration _configuration;

        public TruckIdleRepository(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<List<TruckIdle>> GetTruckIdleAsync()
        {
            var result = new List<TruckIdle>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand())
            {
                cmd.Connection = conn;
                cmd.CommandTimeout = 300; // Increase timeout to 5 minutes
                cmd.CommandType = CommandType.Text;

                cmd.CommandText = @"
                                    SELECT *
                    FROM (
                        SELECT
                            BAS.CHE_NAME,
                            GETDATE() AS RUN_DATE,
                            BAS.T_COM,
                            BAS.T_DRP,
                            BAS.T_CLL,
                            BAS.LAST_LGOFF,
                            BAS.LAST_LGON,
                            BAS.CH,
                            EC.OPERATOR_NAME,
                            EC.TYPE_DESCRIPTION,
                            EC.UNIT_ID_NAME AS UNITS,
                            EC.POW_NAME,
                            EC.POOL_NAME,
                            EC.WORK_QUEUE,
                            EC.TRAVEL_DISTANCE,
                            EC.MOVE_KIND,
                            EC.LOC_SLOT,
                            EC.UNLADEN_LOC_SLOT,
                            EC.LADEN_LOC_SLOT
                        FROM (
                            SELECT
                                COMP.CHE_NAME,
                                COMP.T_COM,
                                COMP.COM_GKEY,
                                MAX(BB.[TIMESTAMP]) AS T_DRP,
                                MAX(BB.GKEY) AS DRP_GKEY,
                                MAX(BL.[TIMESTAMP]) AS T_CLL,
                                MAX(BL.GKEY) AS CLL_GKEY,
                                MAX(BOF.[TIMESTAMP]) AS LAST_LGOFF,
                                MAX(BON.[TIMESTAMP]) AS LAST_LGON,
                                CASE
                                    WHEN MIN(BB.[TIMESTAMP]) IS NULL
                                         OR MIN(BB.[TIMESTAMP]) < COMP.T_COM
                                    THEN 'UNLADEN'
                                    ELSE 'LADEN'
                                END AS CH,
                                CASE
                                    WHEN MAX(BB.GKEY) IS NOT NULL THEN 'LADEN'
                                    ELSE 'UNLADEN'
                                END AS CH1
                            FROM (
                                SELECT
                                    B.CHE_NAME,
                                    MAX(B.[TIMESTAMP]) AS T_COM,
                                    MAX(B.GKEY) AS COM_GKEY
                                FROM scct_dw.OPS_COMMON.XPS_ECEVENT B
                                WHERE B.[TYPE] IN (10)
                                  AND B.[TIMESTAMP] > DATEADD(HOUR, -24, GETDATE())
                                  AND  B.CHE_NAME NOT LIKE '%[^0-9]%'
                                GROUP BY B.CHE_NAME
                            ) COMP
                            LEFT JOIN scct_dw.OPS_COMMON.XPS_ECEVENT BB
                                ON BB.CHE_NAME = COMP.CHE_NAME
                               AND BB.[TYPE] IN (17,16,13,12)
                               AND BB.[TIMESTAMP] > DATEADD(HOUR, -24, GETDATE())
                               AND BB.[TIMESTAMP] > COMP.T_COM
                            LEFT JOIN scct_dw.OPS_COMMON.XPS_ECEVENT BL
                                ON BL.CHE_NAME = COMP.CHE_NAME
                               AND BL.[TYPE] IN (19,18,15,14)
                               AND BL.[TIMESTAMP] > DATEADD(HOUR, -24, GETDATE())
                               AND BL.[TIMESTAMP] > COMP.T_COM
                            LEFT JOIN scct_dw.OPS_COMMON.XPS_ECEVENT BOF
                                ON BOF.CHE_NAME = COMP.CHE_NAME
                               AND BOF.[TYPE] IN (7,2)
                               AND BOF.[TIMESTAMP] > DATEADD(HOUR, -24, GETDATE())
                            LEFT JOIN scct_dw.OPS_COMMON.XPS_ECEVENT BON
                                ON BON.CHE_NAME = COMP.CHE_NAME
                               AND BON.[TYPE] IN (5,1)
                               AND BON.[TIMESTAMP] > DATEADD(HOUR, -24, GETDATE())
                            GROUP BY
                                COMP.CHE_NAME,
                                COMP.T_COM,
                                COMP.COM_GKEY
                        ) BAS
                        INNER JOIN scct_dw.OPS_COMMON.XPS_ECEVENT EC
                            ON EC.GKEY = ISNULL(BAS.DRP_GKEY, ISNULL(BAS.CLL_GKEY, BAS.COM_GKEY))
                        WHERE ISNULL(BAS.LAST_LGOFF, DATEADD(DAY, -1, GETDATE()))
                            < ISNULL(BAS.LAST_LGON, BAS.T_COM)
                    ) bb
                    LEFT JOIN (
                        SELECT
                            C2.SHORT_NAME,
                            ME.MOVE_KIND AS MOVE_KIND2
                        FROM scct_dw.OPS_COMMON.INV_MOVE_EVENT ME
                        INNER JOIN scct_dw.OPS_COMMON.XPS_CHE C2
                            ON ME.CHE_CARRY = C2.GKEY
                        INNER JOIN (
                            SELECT
                                C2.SHORT_NAME,
                                MAX(ME.T_FETCH) AS T_FETCH
                            FROM scct_dw.OPS_COMMON.INV_MOVE_EVENT ME
                            INNER JOIN scct_dw.OPS_COMMON.XPS_CHE C2
                                ON ME.CHE_CARRY = C2.GKEY
                            GROUP BY C2.SHORT_NAME
                        ) A
                            ON A.SHORT_NAME = C2.SHORT_NAME
                           AND A.T_FETCH = ME.T_FETCH
                    ) CC
                        ON CC.SHORT_NAME = bb.CHE_NAME
                ";

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new TruckIdle
                    {
                        Truck = reader["CHE_NAME"].ToString(),
                        CHE_NAME = reader["CHE_NAME"].ToString(),
                        MOVE_KIND = reader["MOVE_KIND"]?.ToString(),
                        MOVE_KIND2 = reader["MOVE_KIND2"]?.ToString(),
                        From_Pos = reader["LOC_SLOT"]?.ToString(),
                        POW = reader["POW_NAME"]?.ToString(),
                        LAST_LGON = reader["LAST_LGON"] as DateTime?,
                        T_COM = reader["T_COM"] as DateTime?,
                        T_CLL = reader["T_CLL"] as DateTime?,
                        T_DRP = reader["T_DRP"] as DateTime?,
                        UserId = reader["OPERATOR_NAME"]?.ToString(),
                        LOC_SLOT = reader["LOC_SLOT"].ToString(),
                        LADEN_LOC_SLOT = reader["LADEN_LOC_SLOT"].ToString(),
                        UNLADEN_LOC_SLOT = reader["UNLADEN_LOC_SLOT"].ToString(),
                        CH = reader["CH"]?.ToString()
                    });
                }
            }
            Console.WriteLine($"Repository: Retrieved {result.Count} records.");
            return result;
        }
    }
}
