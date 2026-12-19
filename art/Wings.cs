using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing {
internal static partial class Studio {
    // Fine overlapping scales in the small areas hidden by the train in
    // the drawing. Each row follows the local tangent of the tail.
    static void ScaleRows(DrawingContext d,double from,double to,double width,double height,
        Func<double,double,Point> arc) {
        var pen=Ink("576B5786",.9);
        for (int j=-5;j<=5;j++) {
            double v=j*height;
            for(double u=from+(j&1)*width*.5;u<=to;u+=width) {
                Point left=arc(u-width*.5,v),right=arc(u+width*.5,v);
                Point top=arc(u,v-height),bottom=arc(u,v+height);
                var tile=new StreamGeometry();
                using (var p=tile.Open()) {
                    p.BeginFigure(left,true,true);
                    p.QuadraticBezierTo(arc(u-width*.2,v-height*.2),top,false,true);
                    p.QuadraticBezierTo(arc(u+width*.3,v-height*.2),right,false,true);
                    p.QuadraticBezierTo(arc(u+width*.2,v+height*.1),bottom,true,true);
                    p.QuadraticBezierTo(arc(u-width*.3,v+height*.25),left,true,true);
                }
                d.DrawGeometry(FadeLine(top.X,top.Y,bottom.X,bottom.Y,
                    "26FFFFFF","08EFDDEE","153F2C75"),pen,tile);
            }
        }
    }

    // The rear view exposes the complete membrane, including both inner
    // finger joints. It is the same piece that folds behind either arm.
    static void Wings() {
        Piece("DragonWing",1009,222,228,247,d=>{
            const string edge="M1184,232 L1179,232 C1150,243 1112,270 1080,298 "+
                "C1036,348 1007,419 1020,460 L1024,460 "+
                "C1023.5,428 1048,386 1085,363 Q1106.2,351.8 1108,380.6 "+
                "L1110.3,380.6 C1112.2,359.5 1142,326.4 1160.3,339.4 "+
                "C1168.8,321.6 1187,314.6 1203.4,324.1 L1206.7,330.9 "+
                "Q1212.3,322.5 1224.5,334 L1229,321 L1226,311 "+
                "C1207,306 1179,287 1173,262 C1171,255.8 1178.9,244 1184,236Z";
            Sample(d,edge);
            Line(d,"48283B43",.75,"M1183,234 Q1164.7,257 1178,275.2");
        });
        // Foremost side membrane. The shank of its partner peeks out
        // behind it during foreshortening and uses a separate pivot.
        Piece("DragonProfile",724,204,187,261,d=>{
            Patch(d,FadeLine(725,289,761,276,"947FAC","C1B3D7","E4DAEE"),
                InkBlue,1.26,"M740.7,272.8 Q754,287 769,284.5 L757,317.8 "+
                "Q752,305 745,311 L731,304 Q729,284 740.7,272.8Z");
            const string edge="M739.5,271.7 Q772.8,302.8 791.8,257.1 "+
                "Q796.2,245 791.8,234 L792.8,230 Q786.5,221.5 784.8,215.1 "+
                "Q783.8,210.3 791.8,213.3 C823.4,225 855.5,265.5 875.3,310 "+
                "C899.3,356 903.1,418 890.7,455.3 L888.4,455 "+
                "C894.9,405.6 865.8,346.8 845.4,346.8 Q830.3,348 828.3,370.5 "+
                "L826.1,370.5 C828.3,337.2 796,308.3 787.5,346.6 "+
                "L785.5,346.6 C792.8,322 768.4,305.4 757.7,320 "+
                "Q752.6,304.5 747.8,310 L743.2,295Z";
            Sample(d,edge);
        });

        // Under the sleeve the scales continue uninterrupted to the hip.
        // Reconstruct just the hidden root and the disappearing end.
        Piece("DragonProfileTail",675,340,320,599,d=>{
            const string hidden="M683,408 C719,486 778,540 806,574.6 "+
                "L834,582 L808.3,431.9 Q771,363 709,361Z";
            Patch(d,FadeLine(735,505,794,467,"746290","AB98C7","CAC0DE","F3EDF8"),InkBlue,1.6,hidden);
            Clip(d,hidden);
            ScaleRows(d,312,652,42,10.8,(u,v)=>new Point(750+.57*(u-457)+v,u-.57*v));
            d.Pop();
            const string end="M857,810 C806,842 752,821 715,805 "+
                "Q730,869 814,886 Q854.6,895 889,861 L891,841Z";
            Patch(d,FadeLine(817,821,829,886,"CDC3DE","DBD3EB","CEC2DF","BEAFD5","A99BC7"),InkBlue,1.6,end);
            Clip(d,end);
            ScaleRows(d,686,914,42,9.2,(u,v)=>new Point(
                u+.0064*(u-803)*v,856-.0037*(u-807)*(u-807)+v));
            Fill(d,FadeLine(827,844,754,841,"00000000","19513284","57726988"),end);
            d.Pop();
            const string shaft="M758,392 Q763,389 765,380 Q788,381 802,391 "+
                "Q794,390 783,397.4 C790,406.4 817,402 827,426.6 Q813,423.7 807.3,425.4 "+
                "C817,438 833,442 842.3,456 L834,456.9 C851.8,465.4 871.3,477.8 876.2,490.2 "+
                "L858,486 C864,500 898,508 906,533.3 L888.4,527 C897.5,546.7 919.5,543.7 936.6,580 "+
                "L916.8,573 C921.7,596 952.6,598.6 959.7,641.7 L942,628.5 "+
                "C950.6,657.2 974.6,668 973.5,716 L959.7,695 "+
                "C969.8,726 977.3,744 972.3,769 L961,751 C963.5,781 963.5,796 957,805 "+
                "L952,792 Q939.8,827.6 928.8,837 L924,833.5 L904,859 L890.6,864.7 L880.8,870 "+
                "L850,815.1 C869.9,798.4 882.9,766.7 882.6,728.3 Q883.4,646.2 806,574.6 Q785.5,512 758,392Z";
            Clip(d,shaft);
            d.PushOpacityMask(FadeLine(761,398,769,396,"00FFFFFF","FFFFFFFF"));
            Sample(d,"M675,340 H995 V620 H675Z");
            d.Pop();
            d.PushOpacityMask(FadeLine(850,815,858.4,810.2,"00FFFFFF","FFFFFFFF"));
            Sample(d,"M675,620 H995 V939 H675Z");
            d.Pop();
            Line(d,"8C615274",1.14,"M806,574.6 Q883.4,646.2 882.6,728.3 C882.9,766.7 869.9,798.4 850,815");
            d.Pop();
        });

        Piece("DragonHook",8,806,202,165,d=>{
            const string root="M43,883 Q88,841 181,815 L197,850 Q123,861 68,905Z";
            Patch(d,FadeLine(80,855,101,893,"9380A8","CFBFDE","C3B3D9","A796C2","816D9D"),InkBlue,1.6,root);
            Clip(d,root);
            ScaleRows(d,23,218,28,7.3,(u,v)=>new Point(
                u+.45*v,866-.47*(u-102)+.0012*(u-102)*(u-102)+v));
            Fill(d,FadeLine(63,875,134,854,"00000000","23544171","7D685473"),root);
            d.Pop();
            const string hook="M59,871 L79.5,886.5 L80.9,896.6 "+
                "C63.6,904.1 50,922.6 67,937 Q84.3,954.3 92,941.4 L95,943.1 "+
                "C83,969 25,961.4 24.2,925 Q24,891.6 59,870.5Z";
            d.PushOpacityMask(FadeLine(59,872,54.2,878,"00FFFFFF","FFFFFFFF"));
            Sample(d,hook);
            d.Pop();
        });

        // The camera sees this continuous spline from waist to the little
        // upturned finial when she faces away. The long silver waist charm
        // and locks remain separate, above this surface.
        Action<DrawingContext,bool> material=(d,low)=>{
            const string baseScale="M1258.6,427 Q1286.6,401.5 1302.7,427.8 "+
                "L1318,462.8 L1325.5,514 L1274,558 Q1258.5,495.7 1258.6,427Z";
            Patch(d,FadeLine(1258,457,1296.5,457,"BAADCA","E7DDEA","F6F1F6","CEC4DB"),"433652",1.24,baseScale);
            Clip(d,baseScale);
            Line(d,"68B090B8",1.4,"M1264,426 Q1300,441 1322,468 M1254,445 Q1300,464 1314,482 "+
                "M1258,466 Q1294,484 1314,506 M1253,487 Q1302,507 1319,536 M1253,514 L1296,557 "+
                "M1266,406 Q1268,500 1308,556 M1292,412 Q1293,488 1317,517 M1252,440 Q1261,518 1287,555");
            d.Pop();
            const string cascade="M1272,452.5 C1288,462.7 1305,458.4 1310.6,456 "+
                "Q1342,477 1341.2,493 Q1331.6,485.7 1325.1,485.8 "+
                "Q1333.7,498 1347.4,514 L1344.9,515 Q1365.2,527.1 1371,548.8 "+
                "Q1362.4,543.4 1353.8,543.6 Q1361.1,557 1379.4,566.4 Q1390,573 1394.4,590.1 "+
                "L1375,584.3 Q1380.9,596.8 1395.5,602.3 Q1410.2,612.3 1416,625.1 "+
                "L1401,622.8 C1408,639 1428.3,630.3 1438,652 L1423,651.3 "+
                "C1431,663.3 1455.3,665.7 1459.7,681 L1444.8,678.3 "+
                "C1452.2,693.6 1484.2,698.5 1491,731 L1475.6,722.8 "+
                "C1483.4,749.5 1510,753.8 1511.5,793.8 L1496,780.6 "+
                "C1495.7,798 1517.9,811 1509.7,840.1 L1502,831.1 "+
                "C1502.2,853.6 1501,872.1 1495.1,882.4 L1493.1,870.8 "+
                "Q1487.4,891.3 1477.3,907.7 L1476.4,904.6 Q1460.5,929.5 1453.4,935.2 "+
                "L1452.9,933.4 C1399.4,986.1 1313.8,968 1338.4,907.9 "+
                "Q1347,892 1369.2,890.7 C1342,904.5 1340.1,951.2 1391.1,937.1 "+
                "C1432.7,912.2 1454,876.8 1454.1,835.5 C1454.6,773.1 1424,745.5 1359.1,680.1 "+
                "C1304,620.9 1270.2,587.5 1261.9,516.1 L1271.5,505.2Z";
            const string inner="M1266,530 Q1274,579 1328,646 C1382,707 1451,744.3 1454.3,831.7 "+
                "C1454.3,879.4 1425.3,923.8 1383.7,938.5 C1340,950.2 1343.1,903.7 1367.1,891.4";
            Sample(d,cascade);
            Clip(d,cascade);
            if(low) Fill(d,FadeLine(1495,701,1464,919,"004F3D7A","0D4E3F87","5042367B"),cascade);
            Line(d,"9F46385A",1.1,inner);
            d.Pop();
        };
        // Cut at the valleys of the raised fins. The polished scales
        // stay on the same continuous surface when the crest rolls behind.
        const string contour="M1305,446 C1314.5,469 1319,477 1325.5,486 "+
            "Q1348,525 1353,544 Q1367.8,560 1375.4,584.8 "+
            "Q1384.4,600.7 1400,623.8 Q1412,635.5 1422.5,651.7 "+
            "Q1436.2,664.3 1444,678.7 Q1463.1,698.2 1475.3,723 "+
            "Q1490,754 1495.6,781 Q1502,802 1501.8,830 "+
            "Q1500.1,853.6 1492.7,870.6 Q1486.1,890.8 1476.4,904.5 L1451.5,935.2 L1434,960";
        foreach(bool low in new[]{false,true}){
            Piece(low?"DragonLower":"DragonCascade",1140,288,458,740,d=>{
                Clip(d,contour+" L1444,998 H1145 V351 H1308 Z");
                material(d,low);
                Line(d,"B9504264",1.35,contour);
                d.Pop();
            });
        }
        Piece("DragonRidge",1140,288,458,740,d=>{
            Clip(d,"M1298,454 Q1321,526 1364,592 C1446,712 1525,781 1470,897 "+
                   "L1452,925 L1477,936 L1561,843 L1525,636 L1437,473 L1352,438Z");
            material(d,false);
            d.Pop();
        });
    }
}
}
