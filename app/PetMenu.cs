using System;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Frostwing
{
    internal static class PetMenu
    {
        internal static ContextMenu Create(int size, bool pinned, bool talk, bool idle, bool autoWalk,
            Action<int> resize, Action togglePin, Action toggleTalk, Action toggleIdle, Action toggleWalk,
            Action play, Action wave, Action spin, Action stroll, Action link, Action preview,
            Action home, Action quit, bool showing=false, bool canPreview=true)
        {
            var menu = (ContextMenu)XamlReader.Parse(Markup);
            for (int i = 0; i < 4; i++)
            {
                int choice = i;
                Connect(menu, i, i == size, delegate { resize(choice); });
            }
            Connect(menu, 4, pinned, togglePin);
            Connect(menu, 5, talk, toggleTalk);
            Connect(menu, 6, idle, toggleIdle);
            Connect(menu, 7, autoWalk, toggleWalk);
            Connect(menu, 8, false, play);
            Connect(menu, 9, false, wave);
            Connect(menu, 10, false, spin);
            Connect(menu, 11, false, stroll);
            Connect(menu, 12, false, link);
            Connect(menu, 13, false, preview);
            ((MenuItem)menu.Items[13]).Header=showing?"结束演示":"演示小龙协作";
            ((MenuItem)menu.Items[13]).IsEnabled=showing||canPreview;
            Connect(menu, 14, false, home);
            Connect(menu, 15, false, quit);
            if(System.Windows.SystemParameters.WorkArea.Height<532)
                for(int i=4;i<menu.Items.Count;i++)((MenuItem)menu.Items[i]).Height=Math.Max(21,(System.Windows.SystemParameters.WorkArea.Height-120)/12);
            return menu;
        }

        private static void Connect(ContextMenu menu, int index, bool active, Action command)
        {
            var item = (MenuItem)menu.Items[index];
            item.IsChecked = active;
            item.Click += delegate { command(); };
        }

        // A self-contained template keeps the executable independent of loose XAML files.
        private const string Markup = @"
<ContextMenu xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
             xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
             FontFamily='Microsoft YaHei UI, Microsoft YaHei' FontSize='13'
             Foreground='#30334E' Background='#FEFEFF' HasDropShadow='False'
             UseLayoutRounding='True' TextOptions.TextFormattingMode='Display'>
    <ContextMenu.Resources>
        <Style TargetType='MenuItem'>
            <Setter Property='Foreground' Value='#30334E'/>
            <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
            <Setter Property='Height' Value='34'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='MenuItem'>
                        <Border x:Name='hit' Background='Transparent' CornerRadius='7' Padding='10,0'>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='26'/>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='Auto'/>
                                </Grid.ColumnDefinitions>
                                <ContentPresenter ContentSource='Icon' VerticalAlignment='Center'
                                                  HorizontalAlignment='Left'/>
                                <ContentPresenter Grid.Column='1' ContentSource='Header'
                                                  VerticalAlignment='Center'/>
                                <Border x:Name='switch' Grid.Column='2' CornerRadius='8'
                                        Width='28' Height='16' Background='#CFD1DF'
                                        Visibility='Collapsed'>
                                    <Ellipse x:Name='dot' Width='12' Height='12'
                                             Margin='2' HorizontalAlignment='Left' Fill='White'/>
                                </Border>
                            </Grid>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsEnabled' Value='False'>
                                <Setter TargetName='hit' Property='Opacity' Value='0.46'/>
                            </Trigger>
                            <Trigger Property='IsHighlighted' Value='True'>
                                <Setter TargetName='hit' Property='Background' Value='#EFEEFC'/>
                            </Trigger>
                            <Trigger Property='IsCheckable' Value='True'>
                                <Setter TargetName='switch' Property='Visibility' Value='Visible'/>
                            </Trigger>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='switch' Property='Background' Value='#268981'/>
                                <Setter TargetName='dot' Property='HorizontalAlignment' Value='Right'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='size' TargetType='MenuItem'>
            <Setter Property='IsCheckable' Value='True'/>
            <Setter Property='Margin' Value='2,4,2,6'/>
            <Setter Property='Height' Value='29'/>
            <Setter Property='Foreground' Value='#545871'/>
            <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='MenuItem'>
                        <Border x:Name='tile' Background='#F3F4F9' CornerRadius='7'>
                            <ContentPresenter ContentSource='Header' HorizontalAlignment='Center'
                                              VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsHighlighted' Value='True'>
                                <Setter TargetName='tile' Property='Background' Value='#E3E2F7'/>
                            </Trigger>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='tile' Property='Background' Value='#6658BA'/>
                                <Setter Property='Foreground' Value='White'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style TargetType='Path'>
            <Setter Property='Stroke' Value='#656788'/>
            <Setter Property='StrokeThickness' Value='1.5'/>
            <Setter Property='StrokeLineJoin' Value='Round'/>
            <Setter Property='StrokeStartLineCap' Value='Round'/>
            <Setter Property='StrokeEndLineCap' Value='Round'/>
            <Setter Property='Width' Value='18'/>
            <Setter Property='Height' Value='18'/>
        </Style>
    </ContextMenu.Resources>
    <ContextMenu.Template>
        <ControlTemplate TargetType='ContextMenu'>
            <Grid Margin='8' Width='208'>
                <Border CornerRadius='13' Background='#FEFEFF'>
                    <Border.Effect>
                        <DropShadowEffect Direction='270' ShadowDepth='2' BlurRadius='8'
                                          Color='#252040' Opacity='0.24'/>
                    </Border.Effect>
                </Border>
                <Border Background='{TemplateBinding Background}' CornerRadius='13'
                        BorderBrush='#DFE0F1' BorderThickness='1' Padding='7'>
                    <StackPanel>
                        <StackPanel Orientation='Horizontal' Margin='10,5,0,6'>
                            <Path Width='18' Height='18' Fill='#6658BA' StrokeThickness='0'
                                  Data='M7,1 Q8,7 14,8 Q8,9 7,15 Q6,9 0,8 Q6,7 7,1 Z M14,10 Q14.5,13 18,14 Q14.5,14.5 14,18 Q13,14.5 10,14 Q13,13 14,10 Z'/>
                            <TextBlock Margin='8,0,0,0' FontWeight='SemiBold'
                                       Text='白龙助手 · 小霜' Foreground='#48416F'/>
                        </StackPanel>
                        <ItemsPresenter/>
                    </StackPanel>
                </Border>
            </Grid>
        </ControlTemplate>
    </ContextMenu.Template>
    <ContextMenu.ItemsPanel>
        <ItemsPanelTemplate>
            <Grid KeyboardNavigation.DirectionalNavigation='Cycle'>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition/><ColumnDefinition/><ColumnDefinition/><ColumnDefinition/>
                </Grid.ColumnDefinitions>
                <Grid.RowDefinitions>
                    <RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                    <RowDefinition Height='Auto'/><RowDefinition Height='Auto'/>
                </Grid.RowDefinitions>
            </Grid>
        </ItemsPanelTemplate>
    </ContextMenu.ItemsPanel>
    <MenuItem Grid.Column='0' Style='{StaticResource size}' Header='迷你'/>
    <MenuItem Grid.Column='1' Style='{StaticResource size}' Header='小号'/>
    <MenuItem Grid.Column='2' Style='{StaticResource size}' Header='标准'/>
    <MenuItem Grid.Column='3' Style='{StaticResource size}' Header='大号'/>
    <MenuItem Grid.Row='1' Grid.ColumnSpan='4' Header='保持置顶' IsCheckable='True'>
        <MenuItem.Icon>
            <Path Data='M9,2 L16,9 M10,3 L5,7 L2,7 L11,16 L11,13 L15,8 M6.5,11.5 L2,16'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='2' Grid.ColumnSpan='4' Header='点击时显示气泡' IsCheckable='True'>
        <MenuItem.Icon>
            <Path Data='M5,3 H13 Q16,3 16,6 V10 Q16,13 13,13 H9 L5,16 V13 Q2,13 2,10 V6 Q2,3 5,3 Z M6,8 H12'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='3' Grid.ColumnSpan='4' Header='自动待机动作' IsCheckable='True'>
        <MenuItem.Icon>
            <Path Data='M3,8 A6,6 0 0 1 14,5 L15,6 M15,2 V6 H11 M15,10 A6,6 0 0 1 4,13 L3,12 M3,16 V12 H7'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='4' Grid.ColumnSpan='4' Header='自动散步' IsCheckable='True'>
        <MenuItem.Icon>
            <Path Data='M6,2 L3,5 L6,8 M3,5 H13 A4,4 0 0 1 13,13 H4 M12,10 L15,13 L12,16'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='5' Grid.ColumnSpan='4' Header='表演一个动作'>
        <MenuItem.Icon>
            <Path Data='M7,2 Q8,8 13,9 Q8,10 7,16 Q6,10 1,9 Q6,8 7,2 Z M14,1 V6 M11.5,3.5 H16.5 M14,12 V16 M12,14 H16'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='6' Grid.ColumnSpan='4' Header='挥手问好'>
        <MenuItem.Icon>
            <Path Data='M4,11 L3,7 Q3,5 5,6 L6,9 L5,4 Q5,2 7,3 L8,8 L8,3 Q9,1 10,3 L11,8 L12,5 Q14,4 14,6 L14,11 Q14,16 9,16 Q6,16 4,13 L1,10 Q1,8 4,11 M14,1 Q17,2 17,5'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='7' Grid.ColumnSpan='4'>
        <MenuItem.Icon>
            <Path Data='M12,6 A7.2,3.9 0 1 1 5,6 M8,3 L12,6 L8,8.5 M9,11 L9,16'/>
        </MenuItem.Icon>
        <MenuItem.Header>
            <StackPanel Orientation='Horizontal'>
                <TextBlock Text='转一圈' />
                <TextBlock Text='双击小霜' Margin='32,1,0,0' Foreground='#72679B' FontSize='11'/>
            </StackPanel>
        </MenuItem.Header>
    </MenuItem>
    <MenuItem Grid.Row='8' Grid.ColumnSpan='4' Header='走一走'>
        <MenuItem.Icon>
            <Path Data='M9,2 A1.6,1.6 0 1 0 12.2,2 A1.6,1.6 0 1 0 9,2 M3,9 L5,6 L9,5 L12,8 L15,8 M9,5 L7,10 L11,12 L12,16 M7,10 L5,14 L2,16'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='9' Grid.ColumnSpan='4' Header='Codex 联动'>
        <MenuItem.Icon>
            <Path Data='M7,10 A3.5,3.5 0 0 1 7,5 L9,3 A3.5,3.5 0 1 1 14,8 L12,10 M11,8 A3.5,3.5 0 0 1 11,13 L9,15 A3.5,3.5 0 1 1 4,10 L6,8'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='10' Grid.ColumnSpan='4' Header='演示小龙协作'>
        <MenuItem.Icon>
            <Path Data='M4,2.5 Q4,1.5 5,2.2 L15,8.4 Q16,9 15,9.6 L5,15.8 Q4,16.5 4,15.5 Z'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='11' Grid.ColumnSpan='4' Header='回到右下角'>
        <MenuItem.Icon>
            <Path Data='M3,4 L11,12 M5,12 H11 V6 M6,16 H15 V7'/>
        </MenuItem.Icon>
    </MenuItem>
    <MenuItem Grid.Row='12' Grid.ColumnSpan='4' Header='退出助手'>
        <MenuItem.Icon>
            <Path Data='M9,2 V9 M5,4.5 A6.5,6.5 0 1 0 13,4.5'/>
        </MenuItem.Icon>
    </MenuItem>
</ContextMenu>";
    }
}
