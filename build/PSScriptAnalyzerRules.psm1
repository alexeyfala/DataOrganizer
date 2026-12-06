# Own rules of PSScriptAnalyzer for the scripts of build: the style that the built-in rules do not check.


function ConvertTo-DiagnosticRecord {
    <#
    .SYNOPSIS
        Makes a finding of an own rule at a place of a script.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.IScriptExtent]
        $Extent,

        [Parameter(Mandatory = $true)]
        [string]
        $Message,

        [Parameter(Mandatory = $true)]
        [string]
        $RuleName
    )

    [Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord]@{
        Message = $Message
        Extent = $Extent
        RuleName = $RuleName
        Severity = 'Warning'
    }
}


function Test-InFunction {
    <#
    .SYNOPSIS
        Tells whether a part of a script lies in a function below another part, or below the top when none is given.
    #>
    [CmdletBinding()]
    [OutputType([bool])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.Ast]
        $Ast,

        [System.Management.Automation.Language.Ast]
        $Within
    )

    $inFunction = $false

    for ($owner = $Ast.Parent; $owner -and $owner -ne $Within; $owner = $owner.Parent) {
        if ($owner -is [System.Management.Automation.Language.FunctionDefinitionAst]) {
            $inFunction = $true
        }
    }

    $inFunction
}


function Get-AssignedVariableName {
    <#
    .SYNOPSIS
        Lists the variables a part of a script declares or assigns, leaving out those of the functions inside it.
    #>
    [CmdletBinding()]
    [OutputType([string])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.Ast]
        $Ast
    )

    $declarations = $Ast.FindAll({ $args[0] -is [System.Management.Automation.Language.ParameterAst] -or $args[0] -is [System.Management.Automation.Language.AssignmentStatementAst] -or $args[0] -is [System.Management.Automation.Language.ForEachStatementAst] }, $true)

    foreach ($declaration in $declarations) {
        if (Test-InFunction -Ast $declaration -Within $Ast) {
            continue
        }

        $variables = if ($declaration -is [System.Management.Automation.Language.ParameterAst]) {
            $declaration.Name
        } elseif ($declaration -is [System.Management.Automation.Language.ForEachStatementAst]) {
            $declaration.Variable
        } else {
            $declaration.Left.FindAll({ $args[0] -is [System.Management.Automation.Language.VariableExpressionAst] }, $true)
        }

        $variables | Where-Object { $_.VariablePath.IsUnqualified } | ForEach-Object { $_.VariablePath.UserPath }
    }
}


function Get-OwnParameter {
    <#
    .SYNOPSIS
        Lists the parameters that a function or a script block declares itself.
    #>
    [CmdletBinding()]
    [OutputType([System.Management.Automation.Language.ParameterAst])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.Ast]
        $Ast
    )

    if ($Ast -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $Ast.Parameters) {
        $Ast.Parameters
    } elseif ($Ast -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $Ast.Body.ParamBlock) {
        $Ast.Body.ParamBlock.Parameters
    } elseif ($Ast -is [System.Management.Automation.Language.ScriptBlockAst] -and $Ast.ParamBlock) {
        $Ast.ParamBlock.Parameters
    }
}


function Get-DeclaredParameterName {
    <#
    .SYNOPSIS
        Gives the spelling of the nearest parameter of a name declared at a place of a script or around it.
    #>
    [CmdletBinding()]
    [OutputType([string])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.Ast]
        $Ast,

        [Parameter(Mandatory = $true)]
        [string]
        $Name
    )

    for ($owner = $Ast; $owner; $owner = $owner.Parent) {
        $declared = @(Get-OwnParameter -Ast $owner | Where-Object { $_.Name.VariablePath.UserPath -eq $Name })

        if ($declared) {
            $declared[0].Name.VariablePath.UserPath

            break
        }
    }
}


function Measure-InlineCommentSpace {
    <#
    .SYNOPSIS
        Checks the space between code and the comment that ends its line.
    .DESCRIPTION
        A comment after code on its line stands two spaces after the code.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.Token[]]
        $Token
    )

    for ($i = 1; $i -lt $Token.Count; $i++) {
        $comment = $Token[$i]
        $code = $Token[$i - 1]
        $endsCode = $comment.Kind -eq [System.Management.Automation.Language.TokenKind]::Comment -and $code.Kind -ne [System.Management.Automation.Language.TokenKind]::NewLine -and $code.Extent.EndLineNumber -eq $comment.Extent.StartLineNumber

        if ($endsCode -and $comment.Extent.StartColumnNumber - $code.Extent.EndColumnNumber -ne 2) {
            ConvertTo-DiagnosticRecord -Extent $comment.Extent -Message 'Two spaces stand between code and the comment that ends its line.' -RuleName $PSCmdlet.MyInvocation.InvocationName
        }
    }
}


function Measure-FunctionParameterSpace {
    <#
    .SYNOPSIS
        Checks the space between the name of a function and its parameters.
    .DESCRIPTION
        A function that declares its parameters in parentheses after its name has one space before them.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.FunctionDefinitionAst]
        $FunctionDefinitionAst
    )

    $declaration = [regex]::Match($FunctionDefinitionAst.Extent.Text, '^\w+\s+' + [regex]::Escape($FunctionDefinitionAst.Name) + '(?<space>\s*)\(')

    if ($declaration.Success -and $declaration.Groups['space'].Value -ne ' ') {
        ConvertTo-DiagnosticRecord -Extent $FunctionDefinitionAst.Extent -Message 'One space stands between the name of a function and its parameters.' -RuleName $PSCmdlet.MyInvocation.InvocationName
    }
}


function Measure-ParameterCasing {
    <#
    .SYNOPSIS
        Checks the spelling of the parameters of a script, its functions and its script blocks.
    .DESCRIPTION
        A parameter starts with a capital letter; its variable and the named arguments in the calls of the functions of
        the script are spelled as it is declared.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.ScriptBlockAst]
        $ScriptBlockAst
    )

    # The rule reads the whole script, which it gets once as the block at the top.
    if ($ScriptBlockAst.Parent) {
        return
    }

    $ruleName = $PSCmdlet.MyInvocation.InvocationName

    foreach ($parameter in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.ParameterAst] }, $true)) {
        $name = $parameter.Name.VariablePath.UserPath

        if ($name -cmatch '^[a-z]') {
            ConvertTo-DiagnosticRecord -Extent $parameter.Name.Extent -Message "The parameter '$name' starts with a capital letter." -RuleName $ruleName
        }
    }

    foreach ($variable in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.VariableExpressionAst] }, $true)) {
        $name = $variable.VariablePath.UserPath -replace '^script:', ''
        $declared = if ($variable.VariablePath.IsScript) {
            Get-DeclaredParameterName -Ast $ScriptBlockAst -Name $name
        } elseif ($variable.VariablePath.IsUnqualified) {
            Get-DeclaredParameterName -Ast $variable -Name $name
        }

        if ($declared -and $declared -cne $name) {
            ConvertTo-DiagnosticRecord -Extent $variable.Extent -Message "The variable '$name' is spelled as its parameter '$declared'." -RuleName $ruleName
        }
    }

    $functions = @{}

    foreach ($function in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) {
        $functions[$function.Name] = $function
    }

    foreach ($command in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.CommandAst] }, $true)) {
        $commandName = $command.GetCommandName()

        if (-not $commandName -or -not $functions.ContainsKey($commandName)) {
            continue
        }

        $parameters = @(Get-OwnParameter -Ast $functions[$commandName] | ForEach-Object { $_.Name.VariablePath.UserPath })

        foreach ($argument in $command.CommandElements | Where-Object { $_ -is [System.Management.Automation.Language.CommandParameterAst] }) {
            $declared = $parameters | Where-Object { $_ -eq $argument.ParameterName } | Select-Object -First 1

            if ($declared -and $declared -cne $argument.ParameterName) {
                ConvertTo-DiagnosticRecord -Extent $argument.Extent -Message "The argument '-$($argument.ParameterName)' is spelled as its parameter '$declared'." -RuleName $ruleName
            }
        }
    }
}


function Measure-HelpPlacement {
    <#
    .SYNOPSIS
        Checks where the help of a function stands.
    .DESCRIPTION
        The help of a function stands inside it, at the start of its body.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.FunctionDefinitionAst]
        $FunctionDefinitionAst
    )

    if ($FunctionDefinitionAst.GetHelpContent() -and $FunctionDefinitionAst.Body.Extent.Text -notmatch '^\{\s*(<#|#)\s*\.[A-Za-z]+') {
        ConvertTo-DiagnosticRecord -Extent $FunctionDefinitionAst.Extent -Message 'The help of a function stands inside it, at its start.' -RuleName $PSCmdlet.MyInvocation.InvocationName
    }
}


function Measure-ScriptVariableScope {
    <#
    .SYNOPSIS
        Checks how a function reads a variable of its script.
    .DESCRIPTION
        A function reads a parameter of its script, or a variable the script assigns outside functions, through
        $script:.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.ScriptBlockAst]
        $ScriptBlockAst
    )

    # The rule reads the whole script, which it gets once as the block at the top.
    if ($ScriptBlockAst.Parent) {
        return
    }

    $scriptNames = @(Get-AssignedVariableName -Ast $ScriptBlockAst)

    foreach ($function in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) {
        $ownNames = @(Get-AssignedVariableName -Ast $function)
        $variables = $function.Body.FindAll({ $args[0] -is [System.Management.Automation.Language.VariableExpressionAst] }, $true)

        foreach ($variable in $variables) {
            $name = $variable.VariablePath.UserPath
            $isScriptName = $variable.VariablePath.IsUnqualified -and $name -in $scriptNames -and $name -notin $ownNames

            if ($isScriptName -and -not (Test-InFunction -Ast $variable -Within $function)) {
                ConvertTo-DiagnosticRecord -Extent $variable.Extent -Message "The function reads '$name', a variable of the script, through `$script:." -RuleName $PSCmdlet.MyInvocation.InvocationName
            }
        }
    }
}


function Measure-ReturnValue {
    <#
    .SYNOPSIS
        Checks how a function gives its value.
    .DESCRIPTION
        A function gives its value as output, with no return.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.ReturnStatementAst]
        $ReturnStatementAst
    )

    if ($ReturnStatementAst.Pipeline -and (Test-InFunction -Ast $ReturnStatementAst)) {
        ConvertTo-DiagnosticRecord -Extent $ReturnStatementAst.Extent -Message 'A function gives its value with no return.' -RuleName $PSCmdlet.MyInvocation.InvocationName
    }
}


function Measure-FunctionBlankLine {
    <#
    .SYNOPSIS
        Checks the blank lines around a function.
    .DESCRIPTION
        Two blank lines stand before a function, or before the comment right above it, and after the function; none
        are needed at the start or the end of the file.
    #>
    [CmdletBinding()]
    [OutputType([Microsoft.Windows.PowerShell.ScriptAnalyzer.Generic.DiagnosticRecord])]
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Language.ScriptBlockAst]
        $ScriptBlockAst
    )

    # The rule reads the whole script, which it gets once as the block at the top.
    if ($ScriptBlockAst.Parent) {
        return
    }

    $ruleName = $PSCmdlet.MyInvocation.InvocationName
    $text = $ScriptBlockAst.Extent.StartScriptPosition.GetFullScript()
    $lines = $text -split '\r?\n'
    $tokens = $null
    [void][System.Management.Automation.Language.Parser]::ParseInput($text, [ref]$tokens, [ref]$null)

    # The comments that stand alone on their lines, by the line they end on.
    $lineComments = @{}

    foreach ($comment in $tokens | Where-Object { $_.Kind -eq [System.Management.Automation.Language.TokenKind]::Comment }) {
        $before = $comment.Extent.StartScriptPosition.Line.Substring(0, $comment.Extent.StartColumnNumber - 1)

        if (-not $before.Trim()) {
            $lineComments[$comment.Extent.EndLineNumber] = $comment
        }
    }

    foreach ($function in $ScriptBlockAst.FindAll({ $args[0] -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) {
        $top = $function.Extent.StartLineNumber

        while ($lineComments.ContainsKey($top - 1)) {
            $top = $lineComments[$top - 1].Extent.StartLineNumber
        }

        # Line numbers count from one, indexes of the lines from zero.
        $above = $top - 2
        $blank = 0

        while ($above -ge 0 -and -not $lines[$above].Trim()) {
            $above--
            $blank++
        }

        if ($above -ge 0 -and $blank -ne 2) {
            ConvertTo-DiagnosticRecord -Extent $function.Extent -Message 'Two blank lines stand before a function and the comment right above it.' -RuleName $ruleName
        }

        $below = $function.Extent.EndLineNumber
        $blank = 0

        while ($below -lt $lines.Count -and -not $lines[$below].Trim()) {
            $below++
            $blank++
        }

        if ($below -lt $lines.Count -and $blank -ne 2) {
            ConvertTo-DiagnosticRecord -Extent $function.Extent -Message 'Two blank lines stand after a function.' -RuleName $ruleName
        }
    }
}


Export-ModuleMember -Function Measure-*
