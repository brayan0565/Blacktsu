param([switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
if (Get-Process -Name Blacktsu -ErrorAction SilentlyContinue) {
    throw 'Ferme le jeu avant le test Ultra.'
}
$source = Join-Path $PSScriptRoot 'data'
$target = Join-Path $PSScriptRoot 'data-ultra'
# Keep test saves separate, including on subsequent launches.
if (!(Test-Path -LiteralPath $target)) {
    Copy-Item -LiteralPath $source -Destination $target -Recurse
}
$ini = '7952987A\settings.ini'
$values = @{
    upscaler_mode='native'; texture_detail='full'; draw_scale='150%'; taa=2
    grass_lod=2; lod_scale=2; tex_lod_scale_global=2
    graphics_quality_preset=3; directional_screen_space_shadow_quality=3
    world_height_shadow_quality=3; small_cull_threshold=0
    ssro_sample_count=8; vehicle_hd_count=8; lens_flares_screen_res_div_exponent=0
    water_reflection_res_x=2048; water_reflection_res_y=1024
}
foreach ($key in @('depth_of_field','vignette','aim_vignette','dark_edges','heat_haze',
    'motion_blur','damage_models_enabled','shadow_alpha_tinted_shadows','shadow_long_shadows',
    'shadow_particle_shadows','tree_tessellation_enabled','volumetrics_raymarch_resolution_unclamped',
    'water_reflection_ssr','map_msaa')) { $values[$key]='on' }
$ultra = $false
$lines = foreach ($line in Get-Content -LiteralPath (Join-Path $source $ini) -Encoding UTF8) {
    if ($line -match '^; Values:') { $ultra = $line -match ', ultra\.' }
    if ($line -match '^(\w+)\s*=') {
        $key = $Matches[1]
        if ($ultra -and $key -notmatch '^(rt_|bvh_)') { $values[$key]='ultra' }
        if ($values.ContainsKey($key)) { "$key = $($values[$key])"; continue }
    }
    $line
}
[IO.File]::WriteAllLines((Join-Path $target $ini), [string[]]$lines, [Text.UTF8Encoding]::new($false))
Write-Host 'Test Ultra : progression separee dans data-ultra. Jouer.cmd pour revenir au profil habituel.'
if ($PrepareOnly) { return }
$env:BLACKTSU_TEST_ULTRA='1'
& (Join-Path $PSScriptRoot 'Jouer.cmd')
exit $LASTEXITCODE
