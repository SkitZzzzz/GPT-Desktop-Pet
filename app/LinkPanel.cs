using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace Frostwing
{
    internal sealed class LinkPanel : Window
    {
        readonly WorkLink link;
        readonly Func<double> time;
        readonly Action save;
        readonly FrameworkElement body;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly TextBlock state,hint,activity,receipt;
        readonly Button registration,remove,play;
        readonly CheckBox[] toggles=new CheckBox[6];
        bool syncing;
        T Get<T>(string name) where T:FrameworkElement {return (T)body.FindName(name);}

        internal LinkPanel(WorkLink link,Func<double> clock,Action changed,Action toggleDemo,Action open){
            this.link=link;time=clock;save=changed;
            Title="小霜 · Codex 联动";
            Width=Math.Min(374,SystemParameters.WorkArea.Width-6);
            MaxHeight=Math.Min(674,SystemParameters.WorkArea.Height-8);
            ResizeMode=ResizeMode.NoResize;
            SizeToContent=SizeToContent.Height;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=Brushes.White;
            UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            body=(FrameworkElement)XamlReader.Parse(Layout);
            Content=body;
            state=Get<TextBlock>("Status");
            hint=Get<TextBlock>("Description");
            activity=Get<TextBlock>("Activity");
            receipt=Get<TextBlock>("Receipt");
            registration=Get<Button>("Install");
            remove=Get<Button>("Remove");
            play=Get<Button>("Preview");
            registration.Click+=delegate{Apply(true);};
            remove.Click+=delegate{Apply(false);};
            play.Click+=delegate{
                if(!link.Work.Previewing && link.Work.HasWork)return;
                Close();toggleDemo();
            };
            Get<Button>("Jump").Click+=delegate{Close();open();};
            for(int i=0;i<toggles.Length;i++){
                var t=Get<CheckBox>("Option"+i);
                toggles[i]=t;
                t.Click+=delegate{OptionsChanged();};
            }
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape)Close();};
            timer.Interval=TimeSpan.FromMilliseconds(350);
            timer.Tick+=delegate{Refresh();};
            Loaded+=delegate{Refresh();timer.Start();};
            Closed+=delegate{timer.Stop();};
            Sync();
        }
        void Apply(bool enable){
            if(link.Register(enable,time()))save();
            Sync();
        }
        void OptionsChanged(){
            if(syncing)return;
            bool was=link.Enabled;
            if(link.Registered)link.Enabled=toggles[0].IsChecked==true;
            link.Work.ShowHelpers=toggles[1].IsChecked==true;
            link.Work.ShowBanner=toggles[2].IsChecked==true;
            link.Work.Celebrate=toggles[3].IsChecked==true;
            link.QuietFull=toggles[4].IsChecked==true;
            link.Balloon=toggles[5].IsChecked==true;
            if(link.Enabled!=was)link.Refresh(time());
            save();Refresh();
        }
        internal void Sync(){
            syncing=true;
            bool[] on={link.Registered && link.Enabled,link.Work.ShowHelpers,link.Work.ShowBanner,
                       link.Work.Celebrate,link.QuietFull,link.Balloon};
            for(int i=0;i<on.Length;i++)toggles[i].IsChecked=on[i];
            toggles[0].IsEnabled=link.Registered;
            syncing=false;
            Refresh();
        }
        void Refresh(){
            var w=link.Work;
            state.Text=link.Status;
            state.Foreground=link.Issue.Length>0?Brushes.Firebrick:link.Heard?Brushes.Teal:Brushes.DarkSlateBlue;
            hint.Text=link.Explanation;
            receipt.Text=link.Receipt;
            receipt.Visibility=link.Heard?Visibility.Visible:Visibility.Collapsed;
            remove.Visibility=link.HasEntries?Visibility.Visible:Visibility.Collapsed;
            registration.Visibility=!link.Registered?Visibility.Visible:Visibility.Collapsed;
            registration.IsEnabled=link.Available;
            registration.Content=link.HasEntries?"更新登记":"登记联动";
            play.Content=w.Previewing?"结束演示":"演示小龙协作";
            play.IsEnabled=w.Previewing || !w.HasWork;
            string summary=w.Current==WorkKind.Idle?"小霜在待命":
                WorkDirector.Short(w.Current)+"  "+WorkDirector.Clock(w.ActiveSeconds);
            if(w.Helpers>0)summary+="    ·    "+w.Helpers+" 只小龙";
            if(w.Running>1)summary+="    ·    "+w.Running+" 个会话";
            activity.Text=(w.Previewing?"演示    ·    ":"")+summary;
        }

        const string Layout=@"
<ScrollViewer xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
              xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
              VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'
              FontFamily='Microsoft YaHei UI, Microsoft YaHei' FontSize='13' Foreground='#322D50'>
<ScrollViewer.Resources>
    <Style TargetType='Button'>
        <Setter Property='Background' Value='#EDEAF9'/>
        <Setter Property='Foreground' Value='#514589'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Padding' Value='12,7'/>
        <Setter Property='MinHeight' Value='31'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='tile' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'
                            CornerRadius='8' BorderThickness='1' BorderBrush='Transparent'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='tile' Property='BorderBrush' Value='#9071CD'/>
                        </Trigger>
                        <Trigger Property='IsKeyboardFocused' Value='True'>
                            <Setter TargetName='tile' Property='BorderBrush' Value='#8D74E0'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='tile' Property='Opacity' Value='0.8'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='tile' Property='Opacity' Value='0.48'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType='CheckBox'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Height' Value='35'/>
        <Setter Property='Foreground' Value='#393551'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='CheckBox'>
                    <Border x:Name='row' Padding='7,0' Background='Transparent' CornerRadius='7'>
                        <Grid>
                            <ContentPresenter VerticalAlignment='Center'/>
                            <Border x:Name='track' CornerRadius='9' Height='18' Width='32'
                                    HorizontalAlignment='Right' Background='#CDC9DC'>
                                <Ellipse x:Name='knob' Margin='2' Width='14' Height='14'
                                         HorizontalAlignment='Left' Fill='White'/>
                            </Border>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='track' Property='Background' Value='#6351B9'/>
                            <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
                        </Trigger>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='row' Property='Background' Value='#F5F4FC'/>
                        </Trigger>
                        <Trigger Property='IsKeyboardFocused' Value='True'>
                            <Setter TargetName='row' Property='Background' Value='#EEEBFA'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='row' Property='Opacity' Value='0.48'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ScrollViewer.Resources>
<StackPanel Margin='17,14,17,17'>
    <Border CornerRadius='15' Padding='15,13,15,14'>
        <Border.Background>
            <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                <GradientStop Color='#F0EDFF' Offset='0'/>
                <GradientStop Color='#ECF6FC' Offset='1'/>
            </LinearGradientBrush>
        </Border.Background>
        <StackPanel>
            <DockPanel LastChildFill='True'>
                <Border DockPanel.Dock='Right' CornerRadius='12' Padding='10,3' Background='#CCFFFFFF'>
                    <TextBlock x:Name='Status' FontSize='12' VerticalAlignment='Center'/>
                </Border>
                <StackPanel Orientation='Horizontal'>
                    <Path Width='22' Height='22' VerticalAlignment='Center' Fill='#7155C1'
                          Data='M9,1 Q10,9 17,10 Q10,11 9,19 Q8,11 1,10 Q8,9 9,1 Z M17,11 Q17,15 21,16 Q17,17 17,21 Q16,17 13,16 Q16,15 17,11 Z'/>
                    <TextBlock FontWeight='SemiBold' FontSize='17' Margin='7,0,0,0' Text='小霜与 Codex'/>
                </StackPanel>
            </DockPanel>
            <TextBlock x:Name='Description' Margin='0,9,0,0' Foreground='#544D73' FontSize='12.5' LineHeight='20' TextWrapping='Wrap'/>
            <TextBlock x:Name='Receipt' Margin='0,7,0,0' FontSize='12' Foreground='#16615D' LineHeight='18' TextWrapping='Wrap'/>
            <DockPanel Margin='0,12,0,0' LastChildFill='True'>
                <StackPanel DockPanel.Dock='Right' Orientation='Horizontal'>
                    <Button x:Name='Install' FontSize='12' Padding='9,4' Background='#6855B8' Foreground='White'/>
                    <Button x:Name='Remove' FontSize='12' Padding='9,4' Margin='5,0,0,0' Background='#D9FFFFFF' Content='解除联动'/>
                </StackPanel>
                <TextBlock x:Name='Activity' FontSize='12' FontWeight='Medium' Foreground='#514A86'
                           TextWrapping='Wrap' VerticalAlignment='Center'/>
            </DockPanel>
        </StackPanel>
    </Border>
    <StackPanel Margin='0,10,0,8'>
        <CheckBox x:Name='Option0' Content='接收 Codex 任务'/>
        <CheckBox x:Name='Option1' Content='显示子代理小龙'/>
        <CheckBox x:Name='Option2' Content='显示任务气泡和用时'/>
        <CheckBox x:Name='Option3' Content='较长任务结束时转一圈'/>
        <CheckBox x:Name='Option4' Content='全屏时隐藏桌宠并暂停提醒'/>
        <CheckBox x:Name='Option5' Content='需要确认或长任务结束时通知我'/>
    </StackPanel>
    <TextBlock Margin='7,0,7,14' FontSize='12' TextWrapping='Wrap' Foreground='#716A89' LineHeight='19'
        Text='联动仅在本机运行。小霜接收动作类型和匿名编号，不保存对话或命令，也不会替你授权。演示无需连接 Codex。'/>
    <Grid>
        <Grid.ColumnDefinitions><ColumnDefinition Width='1.16*'/><ColumnDefinition Width='9'/><ColumnDefinition/></Grid.ColumnDefinitions>
        <Button x:Name='Preview' Content='演示小龙协作' Background='#6250B7' Foreground='White'/>
        <Button x:Name='Jump' Grid.Column='2' Content='回到 Codex'/>
    </Grid>
</StackPanel>
</ScrollViewer>";
    }
}
